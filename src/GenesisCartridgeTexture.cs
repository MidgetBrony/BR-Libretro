using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEngine;

namespace BR_Libretro;

internal static class GenesisCartridgeTexture
{
    private const string Resource = "BR_Libretro.Assets.genesis_cartridge_runtime.png";
    private const int DesignSize = 2048;
    private const int Left = 256;
    private const int Top = 133;
    private const int Right = 1277;
    private const int Bottom = 688;
    private const int BadgeCentreX = 766;
    private const int BadgeRadiusX = 146;
    private const int BadgeRise = 51;
    private const int TitleTop = 66;
    private const int TitleBottom = 131;

    internal static Texture2D Create(Texture2D cover, string title)
    {
        Texture2D template = LoadTemplate();
        if (template == null) return null;

        Color32[] pixels = template.GetPixels32();
        DrawTitle(pixels, template.width, template.height, RomTitle.Clean(title, "GENESIS GAME").ToUpperInvariant());
        if (cover == null)
        {
            template.SetPixels32(pixels);
            template.Apply(true, false);
            return template;
        }
        float scaleX = template.width / (float)DesignSize;
        float scaleY = template.height / (float)DesignSize;
        int left = Mathf.RoundToInt(Left * scaleX);
        int right = Mathf.RoundToInt(Right * scaleX);
        int top = Mathf.RoundToInt(Top * scaleY);
        int bottom = Mathf.RoundToInt(Bottom * scaleY);
        int badgeCentre = Mathf.RoundToInt(BadgeCentreX * scaleX);
        int badgeRadius = Mathf.Max(1, Mathf.RoundToInt(BadgeRadiusX * scaleX));
        int badgeRise = Mathf.RoundToInt(BadgeRise * scaleY);

        int openingWidth = right - left + 1;
        int openingHeight = bottom - top + 1;
        float openingAspect = openingWidth / (float)openingHeight;
        float coverAspect = cover.width / (float)cover.height;
        int drawLeft = left, drawRight = right, drawTop = top, drawBottom = bottom;
        if (coverAspect > openingAspect)
        {
            // Wide artwork already uses the full label width. Stretch only
            // its height so cinematic grids do not leave shallow letterbox
            // bars above and below the printed cartridge label.
            drawTop = top;
            drawBottom = bottom;
        }
        else if (coverAspect < openingAspect)
        {
            int width = Mathf.Max(1, Mathf.RoundToInt(openingHeight * coverAspect));
            drawLeft = left + (openingWidth - width) / 2;
            drawRight = drawLeft + width - 1;
        }

        for (int imageY = drawTop; imageY <= drawBottom; imageY++)
        for (int x = drawLeft; x <= drawRight; x++)
        {
            int boundary = bottom;
            float normalized = Mathf.Abs(x - badgeCentre) / (float)badgeRadius;
            if (normalized < 1f)
                boundary -= Mathf.RoundToInt(badgeRise * Mathf.Sqrt(1f - normalized * normalized));
            if (imageY > boundary) continue;

            float u = (x - drawLeft) / (float)Math.Max(1, drawRight - drawLeft);
            float fromTop = (imageY - drawTop) / (float)Math.Max(1, drawBottom - drawTop);
            float v = 1f - fromTop;
            int pixelY = template.height - 1 - imageY;
            pixels[pixelY * template.width + x] = cover.GetPixelBilinear(u, v);
        }

        template.name = "Genesis cartridge cover texture";
        template.SetPixels32(pixels);
        template.Apply(true, false);
        template.wrapMode = TextureWrapMode.Clamp;
        template.filterMode = FilterMode.Bilinear;
        return template;
    }

    private static void DrawTitle(Color32[] pixels, int textureWidth, int textureHeight, string title)
    {
        int left = Mathf.RoundToInt(Left * textureWidth / (float)DesignSize);
        int right = Mathf.RoundToInt(Right * textureWidth / (float)DesignSize);
        int top = Mathf.RoundToInt(TitleTop * textureHeight / (float)DesignSize);
        int bottom = Mathf.RoundToInt(TitleBottom * textureHeight / (float)DesignSize);
        int width = right - left + 1;
        int height = bottom - top + 1;
        if (width <= 0 || height <= 0 || string.IsNullOrWhiteSpace(title)) return;

        IntPtr dc = CreateCompatibleDC(IntPtr.Zero);
        if (dc == IntPtr.Zero) return;
        IntPtr bitmap = IntPtr.Zero, oldBitmap = IntPtr.Zero, font = IntPtr.Zero, oldFont = IntPtr.Zero;
        try
        {
            var info = new BitmapInfo
            {
                Header = new BitmapInfoHeader
                {
                    Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(), Width = width, Height = -height,
                    Planes = 1, BitCount = 32
                }
            };
            bitmap = CreateDIBSection(dc, ref info, 0, out IntPtr bits, IntPtr.Zero, 0);
            if (bitmap == IntPtr.Zero || bits == IntPtr.Zero) return;
            oldBitmap = SelectObject(dc, bitmap);
            Marshal.Copy(new byte[width * height * 4], 0, bits, width * height * 4);
            SetBkMode(dc, 1);
            SetTextColor(dc, 0x00FFFFFF);

            for (int pointSize = height - 10; pointSize >= 16; pointSize -= 2)
            {
                IntPtr candidate = CreateFontW(-pointSize, 0, 0, 0, 700, 0, 0, 0, 1, 0, 0, 5, 0, "Segoe UI");
                if (candidate == IntPtr.Zero) break;
                IntPtr previous = SelectObject(dc, candidate);
                bool fits = GetTextExtentPoint32W(dc, title, title.Length, out NativeSize measured)
                    && measured.Width <= width - 30;
                SelectObject(dc, previous);
                if (font != IntPtr.Zero) DeleteObject(font);
                font = candidate;
                if (fits) break;
            }
            if (font == IntPtr.Zero) return;
            oldFont = SelectObject(dc, font);
            var bounds = new NativeRect { Left = 15, Top = 0, Right = width - 15, Bottom = height };
            DrawTextW(dc, title, -1, ref bounds, 0x00008025);

            var bytes = new byte[width * height * 4];
            Marshal.Copy(bits, bytes, 0, bytes.Length);
            var titleColor = new Color32(242, 230, 184, 255);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int source = (y * width + x) * 4;
                float alpha = Mathf.Max(bytes[source], Mathf.Max(bytes[source + 1], bytes[source + 2])) / 255f;
                if (alpha <= 0f) continue;
                int pixelY = textureHeight - 1 - (top + y);
                int index = pixelY * textureWidth + left + x;
                pixels[index] = Color32.Lerp(pixels[index], titleColor, alpha);
            }
        }
        finally
        {
            if (oldFont != IntPtr.Zero) SelectObject(dc, oldFont);
            if (font != IntPtr.Zero) DeleteObject(font);
            if (oldBitmap != IntPtr.Zero) SelectObject(dc, oldBitmap);
            if (bitmap != IntPtr.Zero) DeleteObject(bitmap);
            DeleteDC(dc);
        }
    }

    private static Texture2D LoadTemplate()
    {
        using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(Resource);
        if (stream == null) return null;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true);
        if (texture.LoadImage(memory.ToArray())) return texture;
        UnityEngine.Object.Destroy(texture);
        return null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width, Height;
        public ushort Planes, BitCount;
        public uint Compression, ImageSize;
        public int XPixelsPerMeter, YPixelsPerMeter;
        public uint ColorsUsed, ColorsImportant;
    }

    [StructLayout(LayoutKind.Sequential)] private struct BitmapInfo { public BitmapInfoHeader Header; public uint Color; }
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct NativeSize { public int Width, Height; }

    [DllImport("gdi32.dll")] private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(IntPtr dc);
    [DllImport("gdi32.dll")] private static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfo info,
        uint usage, out IntPtr bits, IntPtr section, uint offset);
    [DllImport("gdi32.dll")] private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr obj);
    [DllImport("gdi32.dll")] private static extern int SetBkMode(IntPtr dc, int mode);
    [DllImport("gdi32.dll")] private static extern uint SetTextColor(IntPtr dc, uint color);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "CreateFontW")]
    private static extern IntPtr CreateFontW(int height, int width, int escapement, int orientation,
        int weight, uint italic, uint underline, uint strikeout, uint charset, uint outputPrecision,
        uint clipPrecision, uint quality, uint pitchAndFamily, string face);
    [DllImport("gdi32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetTextExtentPoint32W")]
    private static extern bool GetTextExtentPoint32W(IntPtr dc, string text, int length, out NativeSize measured);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "DrawTextW")]
    private static extern int DrawTextW(IntPtr dc, string text, int length, ref NativeRect bounds, uint format);
}
