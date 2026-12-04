using System.Collections.Generic;
using System.Reflection;
using SteamShelf;
using SteamShelf.ControlHints;
using SteamShelf.PlayerTools;
using SteamShelf.UI;
using UnityEngine;

namespace BR_Libretro;

/// <summary>Visual-only lease. Never clears, moves, or drops held media.</summary>
internal sealed class TvFocusPresentation
{
    private const BindingFlags InstanceFields = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly FieldInfo StackField = typeof(PlayerInteractionTool).GetField("heldStackDisplay", InstanceFields);
    private static readonly FieldInfo InspectorField = typeof(PlayerInteractionTool).GetField("boxInspector", InstanceFields);
    private static readonly FieldInfo MediaStageField = typeof(PlayerInteractionTool).GetField("mediaStageHolder", InstanceFields);
    private static readonly FieldInfo[] NativeHeldFields = {
        typeof(PlayerInteractionTool).GetField("inHandGameBox", InstanceFields),
        typeof(PlayerInteractionTool).GetField("inHandAlbumBox", InstanceFields),
        typeof(PlayerInteractionTool).GetField("inHandVideoBox", InstanceFields)
    };
    private const string GenericHeldPrefix = "BR-MediaAPI Held ";
    private static readonly FieldInfo PreviewField = typeof(ObjectPlacer).GetField("preview", InstanceFields);
    private static readonly FieldInfo FootprintField = typeof(ObjectPlacer).GetField("footprintIndicator", InstanceFields);
    private readonly Dictionary<CanvasGroup, float> alpha = new();
    private readonly Dictionary<Renderer, bool> renderingOff = new();
    private float nextRefresh;

    internal void Begin(PlayerInteractionTool tool)
    {
        nextRefresh = 0f;
        Refresh(tool);
    }

    internal void Refresh(PlayerInteractionTool tool)
    {
        if (Time.unscaledTime < nextRefresh) return;
        nextRefresh = Time.unscaledTime + 0.25f;
        HideUi<Menu_HUD>();
        HideUi<UIControlHintsContainer>();
        HideUi<UIChangeableReticle>();

        // BR-MediaAPI mounts its held Books/ROMs directly under the camera (or
        // the fallback media stage), not under the native held-stack object.
        HideGenericHeldChildren(Camera.main != null ? Camera.main.transform : null);
        if (tool != null)
        {
            HideGenericHeldChildren(MediaStageField?.GetValue(tool) as Transform);
            foreach (var field in NativeHeldFields)
                if (field?.GetValue(tool) is Component model && model != null)
                    HideRenderers(model.gameObject);
            if (StackField?.GetValue(tool) is HeldStackDisplay stack && stack != null)
                HideRenderers(stack.gameObject);
            if (InspectorField?.GetValue(tool) is BoxInspector inspector &&
                inspector != null && inspector.BoxHolder != null)
                HideRenderers(inspector.BoxHolder.gameObject);
        }

        var placer = Singleton<PlayerToolController>.HasInstance()
            ? Singleton<PlayerToolController>.Instance.ObjectPlacer : null;
        if (placer == null) return;
        HideRenderers(PreviewField?.GetValue(placer) as GameObject);
        if (FootprintField?.GetValue(placer) is Component footprint && footprint != null)
            HideRenderers(footprint.gameObject);
    }

    private void HideUi<T>() where T : Component
    {
        foreach (var view in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (view == null || !view.gameObject.scene.IsValid()) continue;
            var group = view.GetComponent<CanvasGroup>() ?? view.gameObject.AddComponent<CanvasGroup>();
            if (!alpha.ContainsKey(group)) alpha.Add(group, group.alpha);
            group.alpha = 0f;
        }
    }

    private void HideGenericHeldChildren(Transform root)
    {
        if (root == null) return;
        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child != null && child.name.StartsWith(GenericHeldPrefix, System.StringComparison.Ordinal))
                HideRenderers(child.gameObject);
        }
    }

    private void HideRenderers(GameObject target)
    {
        if (target == null || !target.scene.IsValid()) return;
        foreach (var renderer in target.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == null) continue;
            if (!renderingOff.ContainsKey(renderer)) renderingOff.Add(renderer, renderer.forceRenderingOff);
            renderer.forceRenderingOff = true;
        }
    }

    internal void Restore()
    {
        foreach (var state in alpha)
            if (state.Key != null) state.Key.alpha = state.Value;
        foreach (var state in renderingOff)
            if (state.Key != null) state.Key.forceRenderingOff = state.Value;
        alpha.Clear();
        renderingOff.Clear();
        nextRefresh = 0f;
    }
}
