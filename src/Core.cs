using Boxroom_TV;
using BR_MediaAPI;
using MelonLoader;
using ModsPanel;
using SteamShelf;
using SteamShelf.ControlHints;
using SteamShelf.Input;
using SteamShelf.Placeables;
using SteamShelf.PlayerTools;
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

[assembly: MelonInfo(typeof(BR_Libretro.Core), "BR-Libretro", "0.6.37", "MidgetBrony")]
[assembly: MelonGame("NestedLoop", "BOXROOM")]
[assembly: MelonAdditionalDependencies("Boxroom_TV", "ModsPanel", "BR_MediaAPI")]

namespace BR_Libretro;

public sealed class Core : MelonMod
{
    private static Core activeInstance;
    private PlayerInteractionTool interaction;
    private HintHandle launchHint;
    private CoreMap coreMap;
    private LibretroRuntime runtime;
    private BoxroomTvDisplayLease displayLease;
    private AudioBridge audio;
    private Camera camera;
    private Vector3 roomCameraPosition;
    private Quaternion roomCameraRotation;
    private FirstPersonController controller;
    private bool previousPlayerCanMove, previousCameraCanMove, primaryWasPressed, tvMode;
    private bool firstFrameAttached;
    private float unfocusedSince = -1f;
    private MelonPreferences_Entry<float> holdToStopSeconds, autoOffMinutes, tvVolume, audioRange;
    private readonly List<InputActionMap> lockedActionMaps = new();
    private readonly List<PlayerInput> lockedPlayerInputs = new();
    private bool applicationQuitting;

    public override void OnInitializeMelon()
    {
        activeInstance = this;
        DataPaths.Ensure();
        RomLifecycleDiagnostics.Initialize();
        coreMap = CoreMap.Load();
        CoreInstaller.Initialize(coreMap);
        MediaApi.Register(new MediaTypeDefinition
        {
            Id = RomMedia.TypeId,
            Key = RomMedia.Key,
            DisplayName = "ROMs",
            ModelType = typeof(RomData),
            Library = new RomMediaLibrary(),
            AllowOnShelves = true,
            ShelfFactory = RomPhysicalMedia.CreateShelf,
            PlaceableId = RomMedia.PlaceableId,
            PlaceableDataFactory = RomPhysicalMedia.GetPlaceableData,
            LoosePrefabFactory = RomPhysicalMedia.CreateLoose,
            HeldPrefabFactory = RomPhysicalMedia.CreateHeld,
            CreateUnplacedMediaBox = true,
            UnplacedMediaBoxId = "BR_Libretro_ROM_Box",
            UnplacedMediaBoxName = "ROM Box",
            UnplacedMediaBoxDescription = "A box containing all discovered, unplaced ROM media",
            UseGenericInteractionLifecycle = true,
            LibraryGroups = RomConsoleUi.CreateGroups(coreMap),
            Visuals = new MediaVisualDefinition
            {
                OnHeld = context => RomPhysicalMedia.ApplyVisual(context.Visual, (RomData)context.Item, RomVisualUsage.Held),
                OnInspect = context => RomPhysicalMedia.ApplyVisual(context.Visual, (RomData)context.Item, RomVisualUsage.Inspect)
            },
            Inspect = new MediaInspectDefinition
            {
                PrimaryActionLabel = "Play",
                PrefabFactory = item => RomPhysicalMedia.CreateInspect((RomData)item),
                OnPrimaryAction = context => activeInstance?.TryStart(context.Item as RomData)
            },
            LibraryFolder = new MediaLibraryFolderOptions
            {
                DefaultPath = DataPaths.Roms,
                SettingId = "BRLibretro.RomLibraryRoot",
                Label = "ROM Library Root",
                PanelTitle = "BR-Libretro ROMs",
                PanelOrder = 125,
                Reload = RomLibrarySystem.Reload,
                GetStatus = RomLibrarySystem.Status,
                ShowRootControls = false
            }
        });
        MelonPreferences_Category prefs = MelonPreferences.CreateCategory("BR-Libretro");
        holdToStopSeconds = prefs.CreateEntry("HoldToStopSeconds", 1.25f, "Hold power key to stop game");
        autoOffMinutes = prefs.CreateEntry("AutoOffMinutes", 15f, "Stop after this many minutes outside TV mode; 0 disables");
        tvVolume = prefs.CreateEntry("Volume", 0.65f, "TV game volume");
        audioRange = prefs.CreateEntry("AudioRange", 3f, "Maximum audible distance from TV");
        InputBindings.Initialize(prefs);
        RegisterSettings();
        LoggerInstance.Msg($"Ready. ROMs are first-class BOXROOM media. Cores: {DataPaths.Cores} | ROM library: {DataPaths.Roms}.");
    }

    public override void OnUpdate()
    {
        InputBindings.UpdateCapture();
        RomArtworkEditor.Tick();
        PlayerInteractionTool tool = GetInteractionTool();
        RomLifecycleDiagnostics.Poll(tool);
        UpdateLaunchHint();
        PlayerInputContext context = Singleton<InputManager>.Instance?.CurrentPlayerInputContext;
        bool primary = (context != null && context.PrimaryPressedThisFrame) || Input.GetKeyDown(KeyCode.E);
        if (primary && !primaryWasPressed && runtime == null) TryStart(tool?.CurrentHeldMediaItem as RomData);
        primaryWasPressed = primary;

        if (runtime == null) return;
        if (displayLease?.IsActive != true)
        {
            LoggerInstance.Warning("BR-Libretro lost its Boxroom-TV display claim; stopping the game.");
            StopRuntime();
            return;
        }
        audio?.Update(displayLease.ScreenCenter, tvVolume.Value, audioRange.Value);
        if (!tvMode && autoOffMinutes.Value > 0f && unfocusedSince >= 0f && Time.unscaledTime - unfocusedSince >= autoOffMinutes.Value * 60f)
        {
            LoggerInstance.Msg("Libretro unattended timer expired; stopping game and restoring TV.");
            StopRuntime(); return;
        }
        if (tvMode) KeepBoxroomInputLocked();
        if (runtime.HasExited) { LoggerInstance.Warning("The libretro session ended; restoring the TV."); StopRuntime(); return; }
        runtime.UpdateInput();
        if (runtime.PumpVideo(out Texture2D texture) && displayLease?.IsActive == true)
        {
            BindScreenTexture(texture);
            if (!firstFrameAttached)
            {
                firstFrameAttached = true;
                LoggerInstance.Msg($"First libretro frame attached to TV ({texture.width}x{texture.height}).");
            }
        }
    }

    private PlayerInteractionTool GetInteractionTool()
    {
        // Unity objects can compare equal to null after their native object is
        // destroyed, even though the managed reference is still non-null.
        if (interaction == null)
            interaction = UnityEngine.Object.FindFirstObjectByType<PlayerInteractionTool>();
        return interaction != null ? interaction : null;
    }

    private void UpdateLaunchHint()
    {
        RomData game = GetInteractionTool()?.CurrentHeldMediaItem as RomData;
        bool available = runtime == null && !ModsUi.IsMenuOpen && game != null &&
                         coreMap?.TryResolve(game, out _) == true && HasLookedAtDisplay();
        if (available)
        {
            launchHint ??= new HintHandle("BRLibretro.Launch", new ControlHint
            {
                actionLabel = "Play ROM on Display",
                bindingKeys = new[] { "Primary" },
                priority = 2
            });
            return;
        }
        ClearLaunchHint();
    }

    private bool HasLookedAtDisplay()
    {
        PlacementTag tag = GetInteractionTool()?.LookingAtPlaceableTag;
        GameImagePainter painter = tag?.GetComponent<GameImagePainter>()
                                   ?? tag?.GetComponentInChildren<GameImagePainter>(true);
        if (painter != null && tag != null) return true;
        Camera view = Camera.main;
        if (view == null || !Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, 4f))
            return false;
        painter = hit.collider.GetComponent<GameImagePainter>()
                  ?? hit.collider.GetComponentInParent<GameImagePainter>();
        tag = hit.collider.GetComponentInParent<PlacementTag>()
              ?? painter?.GetComponentInParent<PlacementTag>();
        painter ??= tag?.GetComponentInChildren<GameImagePainter>(true);
        return painter != null && tag != null;
    }

    private void ClearLaunchHint()
    {
        launchHint?.Dispose();
        launchHint = null;
    }

    private void TryStart(RomData game)
    {
        PlacementTag tag = GetInteractionTool()?.LookingAtPlaceableTag;
        if (game == null) return;

        GameImagePainter painter = tag?.GetComponent<GameImagePainter>()
                                   ?? tag?.GetComponentInChildren<GameImagePainter>(true);
        if (painter == null)
        {
            Camera view = Camera.main;
            if (view == null || !Physics.Raycast(view.transform.position, view.transform.forward, out RaycastHit hit, 4f))
            {
                LoggerInstance.Warning($"Cannot start '{game.DisplayName}': no TV screen is under the crosshair.");
                return;
            }

            painter = hit.collider.GetComponent<GameImagePainter>()
                      ?? hit.collider.GetComponentInParent<GameImagePainter>();
            tag = hit.collider.GetComponentInParent<PlacementTag>()
                  ?? painter?.GetComponentInParent<PlacementTag>();
            painter ??= tag?.GetComponentInChildren<GameImagePainter>(true);
            if (painter == null || tag == null)
            {
                LoggerInstance.Warning($"Cannot start '{game.DisplayName}': the looked-at object is not a supported TV screen.");
                return;
            }
        }
        if (!coreMap.TryResolve(game, out string core))
        {
            LoggerInstance.Warning($"No compatible installed libretro core could resolve '{game.DisplayName}' ({game.PlatformId}). Check {DataPaths.Config}\\core-map.json and {DataPaths.Cores}.");
            ModsUi.ShowToast("No compatible Libretro core is installed for this ROM.");
            return;
        }

        if (!BoxroomTvApi.TryClaimDisplay(painter, tag,
                "com.midgetbrony.br-libretro", "BR-Libretro", out displayLease))
        {
            LoggerInstance.Warning($"Cannot start '{game.DisplayName}': Boxroom-TV rejected this display because it is unsupported or already in use.");
            ModsUi.ShowToast("That screen is unsupported or currently in use.");
            return;
        }

        audio = new AudioBridge();
        try { runtime = LibretroRuntime.Start(core, game, audio); }
        catch
        {
            audio.Dispose();
            audio = null;
            displayLease.Dispose();
            displayLease = null;
            throw;
        }
        firstFrameAttached = false;
        displayLease.RegisterFocusHandlers(
            () => tvMode,
            () => SetTvMode(true),
            () => SetTvMode(false),
            () =>
            {
                LoggerInstance.Msg("F2 held: stopping libretro game and restoring TV.");
                StopRuntime();
            },
            Mathf.Max(0.5f, holdToStopSeconds.Value));
        SetTvMode(true);
        LoggerInstance.Msg($"Starting '{game.DisplayName}' in-process with {core}_libretro.dll. Boxroom-TV owns F2 screen focus.");
    }

    private void SetTvMode(bool active)
    {
        if (runtime == null) return;
        if (active)
        {
            camera = Camera.main;
            if (camera == null) return;
            roomCameraPosition = camera.transform.position; roomCameraRotation = camera.transform.rotation;
            controller = UnityEngine.Object.FindFirstObjectByType<FirstPersonController>();
            if (controller != null) { previousPlayerCanMove = controller.playerCanMove; previousCameraCanMove = controller.cameraCanMove; controller.playerCanMove = false; controller.cameraCanMove = false; }
            LockBoxroomInput();
            Bounds bounds = displayLease.ScreenBounds; Vector3 normal = displayLease.ScreenForward;
            float halfFov = camera.fieldOfView * 0.5f * Mathf.Deg2Rad;
            float verticalDistance = bounds.extents.y / Mathf.Tan(halfFov);
            float horizontalDistance = bounds.extents.x / (Mathf.Tan(halfFov) * Mathf.Max(0.1f, camera.aspect));
            float distance = Mathf.Max(0.25f, Mathf.Max(verticalDistance, horizontalDistance) * 1.12f);
            Vector3 a = bounds.center - normal * distance, b = bounds.center + normal * distance;
            Vector3 position = Vector3.Distance(a, roomCameraPosition) <= Vector3.Distance(b, roomCameraPosition) ? a : b;
            camera.transform.position = position; camera.transform.rotation = Quaternion.LookRotation(bounds.center - position, Vector3.up);
        }
        else
        {
            if (camera != null) { camera.transform.position = roomCameraPosition; camera.transform.rotation = roomCameraRotation; }
            if (controller != null) { controller.playerCanMove = previousPlayerCanMove; controller.cameraCanMove = previousCameraCanMove; }
            UnlockBoxroomInput();
            Input.ResetInputAxes();
        }
        tvMode = active; unfocusedSince = active ? -1f : Time.unscaledTime; runtime.SetInputEnabled(active);
    }

    private void StopRuntime(bool restorePlayerState = true)
    {
        if (restorePlayerState && tvMode) SetTvMode(false);
        else if (!restorePlayerState)
        {
            tvMode = false;
            lockedActionMaps.Clear();
            lockedPlayerInputs.Clear();
            camera = null;
            controller = null;
        }

        LibretroRuntime stoppingRuntime = runtime;
        runtime = null;
        stoppingRuntime?.Dispose();
        audio?.Dispose();
        audio = null;
        if (restorePlayerState) displayLease?.Dispose();
        displayLease = null;
        unfocusedSince = -1f;
        firstFrameAttached = false;
    }

    private void BindScreenTexture(Texture texture)
    {
        if (displayLease?.SetTexture(texture) != true)
            LoggerInstance.Warning("BR-Libretro lost its Boxroom-TV display claim.");
    }

    private void LockBoxroomInput()
    {
        lockedActionMaps.Clear();
        lockedPlayerInputs.Clear();

        foreach (PlayerInput playerInput in UnityEngine.Object.FindObjectsByType<PlayerInput>(FindObjectsSortMode.None))
        {
            if (playerInput == null || !playerInput.inputIsActive) continue;
            lockedPlayerInputs.Add(playerInput);
            playerInput.DeactivateInput();
        }

        object manager = Singleton<InputManager>.Instance;
        if (manager == null) return;
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        foreach (FieldInfo field in manager.GetType().GetFields(flags))
            DisableMapsFrom(field.GetValue(manager));
        foreach (PropertyInfo property in manager.GetType().GetProperties(flags))
        {
            if (!property.CanRead || property.GetIndexParameters().Length != 0) continue;
            try { DisableMapsFrom(property.GetValue(manager)); } catch { }
        }
    }

    private void DisableMapsFrom(object value)
    {
        if (value is InputActionMap map)
        {
            if (map.enabled && !lockedActionMaps.Contains(map)) { lockedActionMaps.Add(map); map.Disable(); }
        }
        else if (value is InputActionAsset asset)
        {
            foreach (InputActionMap candidate in asset.actionMaps)
                if (candidate.enabled && !lockedActionMaps.Contains(candidate)) { lockedActionMaps.Add(candidate); candidate.Disable(); }
        }
    }

    private void KeepBoxroomInputLocked()
    {
        foreach (InputActionMap map in lockedActionMaps)
            if (map != null && map.enabled) map.Disable();
        if (controller != null) { controller.playerCanMove = false; controller.cameraCanMove = false; }
    }

    private void UnlockBoxroomInput()
    {
        foreach (InputActionMap map in lockedActionMaps)
            if (map != null) map.Enable();
        lockedActionMaps.Clear();
        foreach (PlayerInput playerInput in lockedPlayerInputs)
            if (playerInput != null) playerInput.ActivateInput();
        lockedPlayerInputs.Clear();
    }

    private void RegisterSettings()
    {
        ModsPanelApi.RegisterSection("com.midgetbrony.br-libretro", "BR-Libretro", 125).Clear()
            .AddSlider("hold-stop", "Hold F2 to stop", () => holdToStopSeconds.Value,
                value => { holdToStopSeconds.Value = Mathf.Clamp(value, 0.5f, 3f); MelonPreferences.Save(); }, 0.5f, 3f, false, "0.00 sec")
            .AddSlider("auto-off", "Unfocused auto-off timer", () => autoOffMinutes.Value,
                value => { autoOffMinutes.Value = Mathf.Clamp(value, 0f, 60f); MelonPreferences.Save(); }, 0f, 60f, true, "0 min")
            .AddSlider("volume", "Game volume", () => tvVolume.Value,
                value => { tvVolume.Value = Mathf.Clamp01(value); MelonPreferences.Save(); }, 0f, 1f, false, "0%")
            .AddSlider("range", "TV audio range", () => audioRange.Value,
                value => { audioRange.Value = Mathf.Clamp(value, 1f, 8f); MelonPreferences.Save(); }, 1f, 8f, false, "0.0 m")
            .AddLabel("controls", "Boxroom-TV owns F2: tap it to return, or look at this screen and tap it to focus again. Hold F2 to stop the game. ROM controls and cores are managed from Media > ROMs. An auto-off value of 0 disables the timer.");
    }

    public override void OnApplicationQuit()
    {
        applicationQuitting = true;
        LoggerInstance.Msg("BOXROOM quit requested; stopping the active libretro session before engine shutdown.");
        StopRuntime(false);
    }

    public override void OnDeinitializeMelon()
    {
        ClearLaunchHint();
        if (ReferenceEquals(activeInstance, this)) activeInstance = null;
        InputBindings.CancelCapture();
        StopRuntime(!applicationQuitting);
        MediaApi.Unregister(RomMedia.Key);
        RomConsoleUi.Dispose();
    }

    public override void OnSceneWasLoaded(int buildIndex, string sceneName)
    {
        interaction = null;
        ClearLaunchHint();
        RomLifecycleDiagnostics.RecordAll("SceneLoaded.BEFORE-RESET", $"build={buildIndex} scene={sceneName}");
        RomLibrarySystem.ResetTracking();
        RomLifecycleDiagnostics.RecordAll("SceneLoaded.AFTER-RESET", $"build={buildIndex} scene={sceneName}");
    }
}
