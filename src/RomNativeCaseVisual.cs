using SteamShelf;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BR_Libretro;

// Take only the native mesh, materials and typography. ShelfBox/ShelfAlbumBox
// never run on a ROM and no Steam game or music album record gets created.
internal sealed class RomNativeCaseVisual
{
    private readonly Renderer renderer;
    private readonly TextMeshPro frontTitle;
    private readonly Texture2D defaultCover;
    private readonly Texture2D art;
    private readonly int coverSlot;
    private bool? showingArtwork;

    internal Renderer Renderer => renderer;
    internal Vector3 Front { get; }
    internal Vector3 Up { get; }
    internal Color CaseColor => MaterialHelpers.GetColor(renderer, 0);

    private RomNativeCaseVisual(Renderer renderer, TextMeshPro frontTitle, Texture2D defaultCover,
        Texture2D art, int coverSlot, Vector3 front, Vector3 up)
    {
        this.renderer = renderer;
        this.frontTitle = frontTitle;
        this.defaultCover = defaultCover;
        this.art = art;
        this.coverSlot = coverSlot;
        Front = front;
        Up = up;
    }

    internal static RomNativeCaseVisual Create(Transform parent, RomPhysicalFormat format, string title, Texture2D art)
    {
        var config = SteamLibrarySystem.GetConfig();
        if (config == null) return null;
        if (format == RomPhysicalFormat.NativeGameCase && config.ShelfBoxPrefab is ShelfBox game && game != null)
            return Create(parent, game.transform, game.rend, game.Text_Name, game.Text_NameCover, game.nullCover, 1, title, art);
        if (format == RomPhysicalFormat.NativeCdCase && config.ShelfAlbumBoxPrefab is ShelfAlbumBox cd && cd != null)
            return Create(parent, cd.transform, cd.rend, cd.Text_Name, cd.Text_NameCover, cd.nullCover, 2, title, art);
        return null;
    }

    private static RomNativeCaseVisual Create(Transform parent, Transform prefab, Renderer source, TextMeshPro spine,
        TextMeshPro frontTitle, Texture2D defaultCover, int coverSlot, string title, Texture2D art)
    {
        if (source == null || source.GetComponent<MeshFilter>() is not MeshFilter filter || filter.sharedMesh == null)
            return null;
        Material[] materials = source.sharedMaterials;
        if (materials.Length <= coverSlot || materials[coverSlot] == null) return null;

        var mounts = new Dictionary<Transform, Transform> { [prefab] = parent };
        Transform body = Mount(source.transform, prefab, mounts);
        body.gameObject.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
        MeshRenderer renderer = body.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterials = materials;
        renderer.shadowCastingMode = source.shadowCastingMode;
        renderer.receiveShadows = source.receiveShadows;
        AddTitle(spine, prefab, mounts, title);
        TextMeshPro front = AddTitle(frontTitle, prefab, mounts, title);
        Vector3 forward = frontTitle == null ? Vector3.back : prefab.InverseTransformDirection(-frontTitle.transform.forward);
        Vector3 up = frontTitle == null ? Vector3.up : prefab.InverseTransformDirection(frontTitle.transform.up);
        return new RomNativeCaseVisual(renderer, front, defaultCover, art, coverSlot, forward, up);
    }

    internal void SetCaseColor(Color color) => MaterialHelpers.SetColor(renderer, 0, color);

    internal void SetArtworkVisible(bool visible)
    {
        bool show = visible && art != null;
        if (frontTitle != null) frontTitle.enabled = visible && !show;
        if (showingArtwork == show) return;
        showingArtwork = show;
        MaterialHelpers.SetTexture(renderer, coverSlot, show ? art : defaultCover);
    }

    private static Transform Mount(Transform source, Transform prefab, Dictionary<Transform, Transform> mounts)
    {
        if (source == null) return mounts[prefab];
        if (mounts.TryGetValue(source, out Transform result)) return result;
        result = new GameObject(source.name).transform;
        result.SetParent(Mount(source.parent, prefab, mounts), false);
        result.localPosition = source.localPosition;
        result.localRotation = source.localRotation;
        result.localScale = source.localScale;
        mounts.Add(source, result);
        return result;
    }

    private static TextMeshPro AddTitle(TextMeshPro source, Transform prefab, Dictionary<Transform, Transform> mounts,
        string title)
    {
        if (source == null) return null;
        // Copy the text component's visual settings without cloning its native hierarchy or providers.
        Transform mount = Mount(source.transform, prefab, mounts);
        var labelObject = new GameObject("ROM Case Title");
        labelObject.transform.SetParent(mount, false);
        var label = labelObject.AddComponent<TextMeshPro>();
        label.font = source.font;
        label.fontSharedMaterial = source.fontSharedMaterial;
        label.fontSize = source.fontSize;
        label.fontSizeMin = source.fontSizeMin;
        label.fontSizeMax = source.fontSizeMax;
        label.enableAutoSizing = source.enableAutoSizing;
        label.fontStyle = source.fontStyle;
        label.alignment = source.alignment;
        label.overflowMode = source.overflowMode;
        label.textWrappingMode = source.textWrappingMode;
        label.margin = source.margin;
        label.color = source.color;
        label.rectTransform.sizeDelta = source.rectTransform.sizeDelta;
        label.rectTransform.pivot = source.rectTransform.pivot;
        label.richText = false;
        label.text = title;
        return label;
    }
}
