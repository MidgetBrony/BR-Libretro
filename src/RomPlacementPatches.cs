using HarmonyLib;
using SteamShelf.Media;
using SteamShelf.Placeables;
using SteamShelf.PlayerTools;
using System.Reflection;
using UnityEngine;

namespace BR_Libretro;

internal static class RomPlacementPatches
{
    private static readonly FieldInfo HeldMediaField = AccessTools.Field(typeof(PlayerInteractionTool), "currentHeldMediaItem");
    private static readonly FieldInfo LookingAtContainerField = AccessTools.Field(typeof(PlayerInteractionTool), "currentLookingAtContainer");
    private static readonly FieldInfo HitPointField = AccessTools.Field(typeof(PlayerInteractionTool), "currentHitPoint");
    private static readonly FieldInfo ContainerColliderField = AccessTools.Field(typeof(PlaceableMediaContainer), "boxCollider");
    private static readonly FieldInfo PlacementPreviewField = AccessTools.Field(typeof(ObjectPlacer), "preview");
    private static Vector3 freePlacementSurfacePoint;
    private static int freePlacementSurfaceFrame = -1;

    private static bool IsHoldingRom(PlayerInteractionTool tool) => HeldMediaField?.GetValue(tool) is RomData;

    internal static bool IsShelfPlacementTarget(PlayerInteractionTool tool) =>
        LookingAtContainerField?.GetValue(tool) is PlaceableMediaContainer container && container != null ||
        freePlacementSurfaceFrame == Time.frameCount;

    [HarmonyPatch(typeof(PlayerInteractionTool), "CheckLookingAtPlaceable")]
    private static class ShelfTopFreePlacementPatch
    {
        private static void Postfix(PlayerInteractionTool __instance)
        {
            if (!IsHoldingRom(__instance)
                || LookingAtContainerField?.GetValue(__instance) is not PlaceableMediaContainer container
                || HitPointField?.GetValue(__instance) is not Vector3 hitPoint)
                return;

            BoxCollider box = ContainerColliderField?.GetValue(container) as BoxCollider;
            if (box == null || Mathf.Abs(hitPoint.y - box.bounds.max.y) > 0.015f) return;

            // The outer top of shelf furniture is a normal prop surface for a
            // cartridge. Interior faces remain native media-slot targets. Keep
            // the interaction ray's surface point: ObjectPlacer uses a separate
            // mask and can otherwise ray through the furniture to a lower floor.
            freePlacementSurfacePoint = hitPoint;
            freePlacementSurfaceFrame = Time.frameCount;
            LookingAtContainerField.SetValue(__instance, null);
        }
    }

    [HarmonyPatch(typeof(ObjectPlacer), nameof(ObjectPlacer.UpdatePlacement))]
    private static class ShelfTopFreePlacementHeightPatch
    {
        private static void Postfix(ObjectPlacer __instance, bool freePlacement)
        {
            if (!freePlacement || freePlacementSurfaceFrame != Time.frameCount) return;

            GameObject preview = PlacementPreviewField?.GetValue(__instance) as GameObject;
            if (preview == null || preview.GetComponent<RomMediaProp>() == null) return;

            Vector3 position = preview.transform.position;
            position.y = freePlacementSurfacePoint.y;
            preview.transform.position = position;
        }
    }
}
