using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace Loli_doll.Core;

/// <summary>
/// Определение отдельной части тела или слоя скина в проекции 3/4 View (по алгоритмам nogard.dev)
/// </summary>
public class PartDef
{
    public int[]? Base { get; set; }
    public int[]? Over { get; set; }
    public int[] Dest { get; set; } = Array.Empty<int>();
    public int Rot { get; set; } = 0;
    public bool MirrorX { get; set; } = false;
    public float Shade { get; set; } = 1.0f;
    public bool Side { get; set; } = false;
    public bool Hat { get; set; } = false;

    public PartDef() { }

    public PartDef(int[]? b, int[]? o, int[] dest, int rot = 0, bool mirrorX = false, float shade = 1.0f, bool side = false, bool hat = false)
    {
        Base = b;
        Over = o;
        Dest = dest;
        Rot = rot;
        MirrorX = mirrorX;
        Shade = shade;
        Side = side;
        Hat = hat;
    }

    public PartDef CloneWithDest(int dx, int dy, int dw, int dh)
    {
        return new PartDef(Base, Over, new[] { dx, dy, dw, dh }, Rot, MirrorX, Shade, Side, Hat);
    }
}

public static class SkinRenderer
{
    public const int CHIBI_GRID_W = 24;
    public const int CHIBI_GRID_H = 33;
    public const float SIDE_SHADE = 0.84f;
    public const float UNDER_SHADE = 0.72f;
    public const float SOLE_SHADE = 0.86f;

    #region Part Definitions (nogard.dev 3/4 View System)

    // 1. Стандартная 3/4 стойка (34-right)
    private static readonly Dictionary<string, PartDef> Q_STAND_PARTS = new(StringComparer.OrdinalIgnoreCase)
    {
        { "lArmSideHid", new PartDef(new[] { 32, 52, 4, 12 }, new[] { 48, 52, 4, 12 }, new[] { 16, 17, 3, 10 }, 0, false, SIDE_SHADE, true, false) },
        { "bodySideHid", new PartDef(new[] { 16, 20, 4, 12 }, new[] { 16, 36, 4, 12 }, new[] { 5, 17, 4, 10 }, 0, false, SIDE_SHADE, true, false) },
        { "lLegSideHid", new PartDef(new[] { 16, 52, 4, 12 }, new[] { 0, 52, 4, 12 },  new[] { 10, 27, 4, 6 }, 0, false, SIDE_SHADE, true, false) },
        { "rLegSide",    new PartDef(new[] { 0, 20, 4, 12 },  new[] { 0, 36, 4, 12 },  new[] { 5, 27, 4, 6 }, 0, false, SIDE_SHADE, true, false) },
        { "rLegFront",   new PartDef(new[] { 4, 20, 4, 12 },  new[] { 4, 36, 4, 12 },  new[] { 9, 27, 5, 6 }, 0, false, 1.0f, false, false) },
        { "lLegFront",   new PartDef(new[] { 20, 52, 4, 12 }, new[] { 4, 52, 4, 12 },  new[] { 14, 27, 5, 6 }, 0, false, 1.0f, false, false) },
        { "bodySide",    new PartDef(new[] { 16, 20, 4, 12 }, new[] { 16, 36, 4, 12 }, new[] { 8, 17, 1, 10 }, 0, false, SIDE_SHADE, true, false) },
        { "bodyFront",   new PartDef(new[] { 20, 20, 8, 12 }, new[] { 20, 36, 8, 12 }, new[] { 9, 17, 10, 10 }, 0, false, 1.0f, false, false) },
        { "rArmSide",    new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 2, 17, 3, 10 }, 0, false, SIDE_SHADE, true, false) },
        { "rArmFront",   new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 5, 17, 4, 10 }, 0, false, 1.0f, false, false) },
        { "lArmFront",   new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, 17, 3, 10 }, 0, false, 1.0f, false, false) },
        { "headSide",    new PartDef(new[] { 0, 8, 8, 8 },    new[] { 32, 8, 8, 8 },   new[] { 1, 1, 6, 16 }, 0, false, SIDE_SHADE, true, false) },
        { "headFront",   new PartDef(new[] { 8, 8, 8, 8 },    new[] { 40, 8, 8, 8 },   new[] { 7, 1, 16, 16 }, 0, false, 1.0f, false, false) },
        { "hatSide",     new PartDef(null,                    new[] { 32, 8, 8, 8 },   new[] { 0, 0, 6, 18 }, 0, false, SIDE_SHADE, true, true) },
        { "hatFront",    new PartDef(null,                    new[] { 40, 8, 8, 8 },   new[] { 6, 0, 18, 18 }, 0, false, 1.0f, false, true) }
    };

    private static readonly string[] STAND_ORDER =
    {
        "lArmSideHid", "bodySideHid", "lLegSideHid",
        "rLegSide", "rLegFront", "lLegFront",
        "bodySide", "bodyFront",
        "rArmSide", "rArmFront", "lArmFront",
        "headSide", "headFront",
        "hatSide", "hatFront"
    };

    // 2. 3/4 сидячая поза (ножки вытянуты вперед со смотрящими на зрителя подошвами)
    private static readonly Dictionary<string, PartDef> Q_SIT_PARTS = new(StringComparer.OrdinalIgnoreCase)
    {
        { "lArmSideHid",    new PartDef(new[] { 32, 52, 4, 12 }, new[] { 48, 52, 4, 12 }, new[] { 16, 17, 3, 10 }, 0, false, SIDE_SHADE, true, false) },
        { "bodySideHidSit", new PartDef(new[] { 16, 20, 4, 12 }, new[] { 16, 36, 4, 12 }, new[] { 5, 17, 4, 8 }, 0, false, SIDE_SHADE, true, false) },
        { "bodySideSit",    new PartDef(new[] { 16, 20, 4, 12 }, new[] { 16, 36, 4, 12 }, new[] { 8, 17, 1, 8 }, 0, false, SIDE_SHADE, true, false) },
        { "bodyFrontSit",   new PartDef(new[] { 20, 20, 8, 12 }, new[] { 20, 36, 8, 12 }, new[] { 9, 17, 10, 8 }, 0, false, 1.0f, false, false) },
        { "lArmFront",      new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, 17, 3, 10 }, 0, false, 1.0f, false, false) },
        { "rArmSide",       new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 2, 17, 3, 10 }, 0, false, SIDE_SHADE, true, false) },
        { "rArmFront",      new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 5, 17, 4, 10 }, 0, false, 1.0f, false, false) },
        { "rLegSitHip",     new PartDef(new[] { 4, 16, 4, 4 },   new[] { 4, 32, 4, 4 },   new[] { 5, 24, 4, 5 }, 90, false, UNDER_SHADE, false, false) },
        { "lLegSit",        new PartDef(new[] { 16, 52, 4, 12 }, new[] { 0, 52, 4, 12 },  new[] { 12, 24, 8, 5 }, 270, false, UNDER_SHADE, false, false) },
        { "lLegSitSole",    new PartDef(new[] { 24, 48, 4, 4 },  new[] { 8, 48, 4, 4 },   new[] { 20, 24, 5, 5 }, 90, true, SOLE_SHADE, false, false) },
        { "rLegSit",        new PartDef(new[] { 0, 20, 4, 12 },  new[] { 0, 36, 4, 12 },  new[] { 9, 24, 6, 5 }, 270, false, SIDE_SHADE, false, false) },
        { "rLegSitSole",    new PartDef(new[] { 8, 16, 4, 4 },   new[] { 8, 32, 4, 4 },   new[] { 15, 24, 5, 5 }, 90, true, 1.0f, false, false) },
        { "headSide",       new PartDef(new[] { 0, 8, 8, 8 },    new[] { 32, 8, 8, 8 },   new[] { 1, 1, 6, 16 }, 0, false, SIDE_SHADE, true, false) },
        { "headFront",      new PartDef(new[] { 8, 8, 8, 8 },    new[] { 40, 8, 8, 8 },   new[] { 7, 1, 16, 16 }, 0, false, 1.0f, false, false) },
        { "hatSide",        new PartDef(null,                    new[] { 32, 8, 8, 8 },   new[] { 0, 0, 6, 18 }, 0, false, SIDE_SHADE, true, true) },
        { "hatFront",       new PartDef(null,                    new[] { 40, 8, 8, 8 },   new[] { 6, 0, 18, 18 }, 0, false, 1.0f, false, true) }
    };

    private static readonly string[] SIT_ORDER =
    {
        "lArmSideHid", "bodySideHidSit", "bodySideSit", "bodyFrontSit",
        "lArmFront", "lLegSit", "lLegSitSole",
        "rLegSitHip", "rLegSit", "rLegSitSole",
        "rArmSide", "rArmFront",
        "headSide", "headFront",
        "hatSide", "hatFront"
    };

    #endregion

    #region Coordinate Mapping (Symmetry & UVs)

    public static int[] GetKr(int srcDim, int dstDim)
    {
        int[] arr = new int[dstDim];
        int half = dstDim / 2;
        for (int r = 0; r < half; r++)
        {
            int o = Math.Min(srcDim - 1, (int)Math.Floor((r + 0.5) * srcDim / dstDim));
            arr[r] = o;
            arr[dstDim - 1 - r] = srcDim - 1 - o;
        }
        if ((dstDim % 2) == 1)
        {
            int mid = dstDim / 2;
            arr[mid] = Math.Min(srcDim - 1, (int)Math.Floor((mid + 0.5) * srcDim / dstDim));
        }
        return arr;
    }

    public static int[] GetFr(int srcDim, int dstDim)
    {
        int[] arr = new int[dstDim];
        for (int r = 0; r < dstDim; r++)
        {
            arr[r] = Math.Min(srcDim - 1, (int)Math.Floor((r + 0.5) * srcDim / dstDim));
        }
        return arr;
    }

    #endregion

    #region 3/4 Engine Core Drawing

    public static uint[] RenderRaw34(
        Bitmap skin,
        Dictionary<string, PartDef> parts,
        string[] order,
        int canvasW = CHIBI_GRID_W,
        int canvasH = CHIBI_GRID_H,
        int dxOffset = 0,
        int dyOffset = 0,
        int headDy = 0,
        int bodyDy = 0,
        bool blush = false,
        bool sleepEyes = false)
    {
        uint[] canvas = new uint[canvasW * canvasH];

        // Кэшируем пиксели скина в uint[] для мгновенного доступа
        int skinW = skin.Width;
        int skinH = skin.Height;
        int[] skinPixels = new int[skinW * skinH];
        var bData = skin.LockBits(new Rectangle(0, 0, skinW, skinH), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        try
        {
            System.Runtime.InteropServices.Marshal.Copy(bData.Scan0, skinPixels, 0, skinPixels.Length);
        }
        finally
        {
            skin.UnlockBits(bData);
        }

        foreach (var name in order)
        {
            if (!parts.TryGetValue(name, out var p)) continue;

            int dx = p.Dest[0] + dxOffset;
            int dy = p.Dest[1] + dyOffset;
            int dw = p.Dest[2];
            int dh = p.Dest[3];

            if (name.StartsWith("head", StringComparison.OrdinalIgnoreCase) || name.StartsWith("hat", StringComparison.OrdinalIgnoreCase))
                dy += headDy;
            else if (name.StartsWith("body", StringComparison.OrdinalIgnoreCase) || name.StartsWith("rArm", StringComparison.OrdinalIgnoreCase) || name.StartsWith("lArm", StringComparison.OrdinalIgnoreCase))
                dy += bodyDy;

            int[]? srcBox = p.Base ?? p.Over;
            if (srcBox == null) continue;

            int sx = srcBox[0], sy = srcBox[1], sw = srcBox[2], sh = srcBox[3];

            bool hasOver = (p.Over != null && p.Base != null);
            int ox = hasOver ? p.Over![0] : 0;
            int oy = hasOver ? p.Over![1] : 0;

            int rot = p.Rot;
            bool swapped = (rot == 90 || rot == 270);
            int Wt = swapped ? dh : dw;
            int Ve = swapped ? dw : dh;

            int[] st = GetKr(sw, Wt);
            if (p.MirrorX)
                Array.Reverse(st);
            int[] fr = GetFr(sh, Ve);

            float shadeMul = p.Shade;
            if (p.Side && Math.Abs(shadeMul - 1.0f) < 0.001f)
                shadeMul = SIDE_SHADE;

            for (int cy = 0; cy < dh; cy++)
            {
                for (int cx = 0; cx < dw; cx++)
                {
                    int Ot, Et;
                    if (rot == 180)
                    {
                        Ot = dw - 1 - cx;
                        Et = dh - 1 - cy;
                    }
                    else if (rot == 90)
                    {
                        Ot = cy;
                        Et = Ve - 1 - cx;
                    }
                    else if (rot == 270)
                    {
                        Ot = Wt - 1 - cy;
                        Et = cx;
                    }
                    else
                    {
                        Ot = cx;
                        Et = cy;
                    }

                    int px = sx + st[Ot];
                    int py = sy + fr[Et];

                    uint basePx = (uint)skinPixels[py * skinW + px];
                    byte a = (byte)((basePx >> 24) & 0xFF);
                    byte r = (byte)((basePx >> 16) & 0xFF);
                    byte g = (byte)((basePx >> 8) & 0xFF);
                    byte b = (byte)(basePx & 0xFF);

                    if (hasOver)
                    {
                        int opx = ox + st[Ot];
                        int opy = oy + fr[Et];
                        uint overPx = (uint)skinPixels[opy * skinW + opx];
                        byte oa = (byte)((overPx >> 24) & 0xFF);
                        if (oa >= 128)
                        {
                            byte or = (byte)((overPx >> 16) & 0xFF);
                            byte og = (byte)((overPx >> 8) & 0xFF);
                            byte ob = (byte)(overPx & 0xFF);

                            float s = oa / 255.0f;
                            if (a >= 128)
                            {
                                r = (byte)Math.Min(255, (int)Math.Round(r + (or - r) * s));
                                g = (byte)Math.Min(255, (int)Math.Round(g + (og - g) * s));
                                b = (byte)Math.Min(255, (int)Math.Round(b + (ob - b) * s));
                            }
                            else
                            {
                                r = or;
                                g = og;
                                b = ob;
                                a = oa;
                            }
                        }
                    }

                    if (a >= 128)
                    {
                        if (shadeMul < 0.999f)
                        {
                            r = (byte)(r * shadeMul);
                            g = (byte)(g * shadeMul);
                            b = (byte)(b * shadeMul);
                        }

                        int destX = dx + cx;
                        int destY = dy + cy;
                        if (destX >= 0 && destX < canvasW && destY >= 0 && destY < canvasH)
                        {
                            canvas[destY * canvasW + destX] = ((uint)a << 24) | ((uint)r << 16) | ((uint)g << 8) | b;
                        }
                    }
                }
            }
        }

        // Дополнительные эмоции (румянец / закрытые глазки)
        if (blush)
        {
            ApplyBlush(canvas, canvasW, canvasH, dxOffset, dyOffset + headDy);
        }
        if (sleepEyes)
        {
            ApplySleepEyes(canvas, canvasW, canvasH, dxOffset, dyOffset + headDy);
        }

        return canvas;
    }

    private static void ApplyBlush(uint[] canvas, int w, int h, int dx, int dy)
    {
        // Румяна на щечках фронтальной грани лица (dx+7)
        int[] blushXs = { 9, 10, 16, 17 };
        int blushY = 11;
        foreach (int bx in blushXs)
        {
            int cx = dx + bx;
            int cy = dy + blushY;
            if (cx >= 0 && cx < w && cy >= 0 && cy < h)
            {
                uint existing = canvas[cy * w + cx];
                if ((existing & 0xFF000000) != 0)
                {
                    byte er = (byte)((existing >> 16) & 0xFF);
                    byte eg = (byte)((existing >> 8) & 0xFF);
                    byte eb = (byte)(existing & 0xFF);
                    byte nr = (byte)Math.Min(255, er + 40);
                    byte ng = (byte)Math.Max(0, eg - 20);
                    byte nb = (byte)Math.Min(255, eb + 15);
                    canvas[cy * w + cx] = 0xFF000000 | ((uint)nr << 16) | ((uint)ng << 8) | nb;
                }
            }
        }
    }

    private static void ApplySleepEyes(uint[] canvas, int w, int h, int dx, int dy)
    {
        uint eyeColor = 0xFF4A3830; // Темный цвет закрытых ресниц
        int[] eyeXs = { 10, 11, 16, 17 };
        int eyeY = 10;
        foreach (int ex in eyeXs)
        {
            int cx = dx + ex;
            int cy = dy + eyeY;
            if (cx >= 0 && cx < w && cy >= 0 && cy < h)
                canvas[cy * w + cx] = eyeColor;
        }
    }

    public static Bitmap RenderChibi34ToBitmap(
        Bitmap skin,
        Dictionary<string, PartDef> parts,
        string[] order,
        int outW,
        int outH,
        int drawX = 0,
        int drawY = 0,
        int headDy = 0,
        int bodyDy = 0,
        bool blush = false,
        bool sleepEyes = false,
        int scale = 1)
    {
        uint[] raw = RenderRaw34(skin, parts, order, CHIBI_GRID_W, CHIBI_GRID_H, 0, 0, headDy, bodyDy, blush, sleepEyes);

        int[] dstPixels = new int[outW * outH];

        for (int y = 0; y < CHIBI_GRID_H; y++)
        {
            for (int x = 0; x < CHIBI_GRID_W; x++)
            {
                uint c = raw[y * CHIBI_GRID_W + x];
                if ((c >> 24) < 10) continue;

                int targetX = drawX + x * scale;
                int targetY = drawY + y * scale;

                for (int sy = 0; sy < scale; sy++)
                {
                    int py = targetY + sy;
                    if (py < 0 || py >= outH) continue;
                    for (int sx = 0; sx < scale; sx++)
                    {
                        int px = targetX + sx;
                        if (px < 0 || px >= outW) continue;
                        dstPixels[py * outW + px] = (int)c;
                    }
                }
            }
        }

        var result = new Bitmap(outW, outH, PixelFormat.Format32bppArgb);
        var bData = result.LockBits(new Rectangle(0, 0, outW, outH), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            System.Runtime.InteropServices.Marshal.Copy(dstPixels, 0, bData.Scan0, dstPixels.Length);
        }
        finally
        {
            result.UnlockBits(bData);
        }

        return result;
    }

    #endregion

    #region Public Preview Renderers (Гардероб и инспектор)

    /// <summary>
    /// Главное 3/4 View превью для карточек каталога гардероба и правого инспектора
    /// </summary>
    public static BitmapSource? RenderChibiPreview(Bitmap skin)
    {
        if (skin == null) return null;

        try
        {
            // Масштабируем пиксельную 24x33 сетку в 6x (144 x 198)
            using var bmp = RenderChibi34ToBitmap(
                skin,
                Q_STAND_PARTS,
                STAND_ORDER,
                outW: 144,
                outH: 198,
                drawX: 0,
                drawY: 0,
                scale: 6);

            return ToBitmapSource(bmp);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка рендера 3/4 превью: {ex.Message}");
            return null;
        }
    }

    /// <summary>
    /// Фронтальное 2D чиби-превью
    /// </summary>
    public static BitmapSource? RenderChibiFrontPreview(Bitmap skin)
    {
        if (skin == null) return null;

        try
        {
            using var bmp = new Bitmap(72, 96, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);
            SetupGraphics(g);

            void DrawPart(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
            {
                g.DrawImage(skin, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
            }

            DrawPart(4, 20, 4, 12, 24, 68, 10, 22);
            DrawPart(4, 36, 4, 12, 24, 68, 10, 22);
            DrawPart(20, 52, 4, 12, 36, 68, 10, 22);
            DrawPart(4, 52, 4, 12, 36, 68, 10, 22);
            DrawPart(20, 20, 8, 12, 24, 46, 22, 24);
            DrawPart(20, 36, 8, 12, 24, 46, 22, 24);
            DrawPart(44, 20, 4, 12, 14, 47, 10, 21);
            DrawPart(44, 36, 4, 12, 14, 47, 10, 21);
            DrawPart(36, 52, 4, 12, 46, 47, 10, 21);
            DrawPart(52, 52, 4, 12, 46, 47, 10, 21);
            DrawPart(8, 8, 8, 8, 13, 6, 44, 44);
            DrawPart(40, 8, 8, 8, 11, 4, 48, 48);

            using var finalBmp = new Bitmap(144, 192, PixelFormat.Format32bppArgb);
            using var fg = Graphics.FromImage(finalBmp);
            SetupGraphics(fg);
            fg.DrawImage(bmp, 0, 0, 144, 192);

            return ToBitmapSource(finalBmp);
        }
        catch
        {
            return null;
        }
    }

    public static BitmapSource? RenderFacePreview(Bitmap skin)
    {
        if (skin == null) return null;

        try
        {
            using var bmp = new Bitmap(64, 64, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);
            SetupGraphics(g);

            g.DrawImage(skin, new Rectangle(0, 0, 64, 64), new Rectangle(8, 8, 8, 8), GraphicsUnit.Pixel);
            g.DrawImage(skin, new Rectangle(0, 0, 64, 64), new Rectangle(40, 8, 8, 8), GraphicsUnit.Pixel);

            return ToBitmapSource(bmp);
        }
        catch
        {
            return null;
        }
    }

    public static BitmapSource? RenderClassicPreview(Bitmap skin)
    {
        if (skin == null) return null;

        try
        {
            using var bmp = new Bitmap(16, 32, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);
            SetupGraphics(g);

            void DrawPart(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
            {
                g.DrawImage(skin, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
            }

            DrawPart(4, 20, 4, 12, 4, 20, 4, 12);
            DrawPart(4, 36, 4, 12, 4, 20, 4, 12);
            DrawPart(20, 52, 4, 12, 8, 20, 4, 12);
            DrawPart(4, 52, 4, 12, 8, 20, 4, 12);

            DrawPart(20, 20, 8, 12, 4, 8, 8, 12);
            DrawPart(20, 36, 8, 12, 4, 8, 8, 12);

            DrawPart(44, 20, 4, 12, 0, 8, 4, 12);
            DrawPart(44, 36, 4, 12, 0, 8, 4, 12);
            DrawPart(36, 52, 4, 12, 12, 8, 4, 12);
            DrawPart(52, 52, 4, 12, 12, 8, 4, 12);

            DrawPart(8, 8, 8, 8, 4, 0, 8, 8);
            DrawPart(40, 8, 8, 8, 4, 0, 8, 8);

            using var finalBmp = new Bitmap(128, 256, PixelFormat.Format32bppArgb);
            using var fg = Graphics.FromImage(finalBmp);
            SetupGraphics(fg);
            fg.DrawImage(bmp, 0, 0, 128, 256);

            return ToBitmapSource(finalBmp);
        }
        catch
        {
            return null;
        }
    }

    #endregion

    #region Desktop Companion Animation Generator (3/4 View)

    /// <summary>
    /// Генерирует все анимационные клипы для живого персонажа на рабочем столе в ракурсе 3/4
    /// </summary>
    public static Dictionary<string, AnimationClip> GenerateSkinAnimationClips(Bitmap skin)
    {
        var dict = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
        if (skin == null) return dict;

        // Предварительный рендеринг базовых кадров в ячейку 65x54
        var sit0 = RenderChibiSittingFrame(skin, 0);
        var sit1 = RenderChibiSittingFrame(skin, 1);
        var stand0 = RenderChibiStandingFrame(skin, 0);
        var stand1 = RenderChibiStandingFrame(skin, 1);

        var joy0 = RenderChibiJoyFrame(skin, 0);
        var joy1 = RenderChibiJoyFrame(skin, 1);
        var joy2 = RenderChibiJoyFrame(skin, 2);

        var wave0 = RenderChibiWaveFrame(skin, 0);
        var wave1 = RenderChibiWaveFrame(skin, 1);

        var swayLeft = RenderChibiSwayFrame(skin, -1);
        var swayRight = RenderChibiSwayFrame(skin, 1);

        var love0 = RenderChibiLoveFrame(skin, 0);
        var love1 = RenderChibiLoveFrame(skin, 1);

        var sleep0 = RenderChibiSleepFrame(skin, 0);
        var sleep1 = RenderChibiSleepFrame(skin, 1);

        var drag0 = RenderChibiDragFrame(skin, 0);
        var drag1 = RenderChibiDragFrame(skin, 1);

        // 1. sit (основное состояние на панели задач)
        dict["sit"] = new AnimationClip
        {
            Name = "sit",
            FrameCount = 2,
            DelaysMs = new[] { 600, 600 },
            Frames = new[] { sit0, sit1 }
        };

        // 2. idle & standtall (стоит)
        dict["idle"] = new AnimationClip
        {
            Name = "idle",
            FrameCount = 2,
            DelaysMs = new[] { 500, 500 },
            Frames = new[] { stand0, stand1 }
        };
        dict["standtall"] = new AnimationClip
        {
            Name = "standtall",
            FrameCount = 4,
            DelaysMs = new[] { 350, 600, 600, 350 },
            Frames = new[] { sit0, stand0, stand1, sit0 }
        };

        // 3. joy, bounce, celebrate, cheer
        dict["joy"] = new AnimationClip
        {
            Name = "joy",
            FrameCount = 4,
            DelaysMs = new[] { 160, 250, 250, 160 },
            Frames = new[] { sit0, joy0, joy1, joy2 }
        };
        dict["bounce"] = dict["joy"];
        dict["celebrate"] = dict["joy"];
        dict["cheer"] = dict["joy"];

        // 4. wave (помахать ручкой)
        dict["wave"] = new AnimationClip
        {
            Name = "wave",
            FrameCount = 4,
            DelaysMs = new[] { 220, 220, 220, 220 },
            Frames = new[] { wave0, wave1, wave0, sit0 }
        };

        // 5. happysway & dance (покачивание / танец)
        dict["happysway"] = new AnimationClip
        {
            Name = "happysway",
            FrameCount = 4,
            DelaysMs = new[] { 300, 300, 300, 300 },
            Frames = new[] { swayLeft, sit0, swayRight, sit1 }
        };
        dict["dance"] = dict["happysway"];
        dict["piglindance"] = dict["happysway"];

        // 6. love (мурчит от поглаживания)
        dict["love"] = new AnimationClip
        {
            Name = "love",
            FrameCount = 4,
            DelaysMs = new[] { 250, 400, 400, 250 },
            Frames = new[] { love0, love1, love0, sit0 }
        };

        // 7. sulk (смущается)
        dict["sulk"] = new AnimationClip
        {
            Name = "sulk",
            FrameCount = 2,
            DelaysMs = new[] { 450, 450 },
            Frames = new[] { love0, love1 }
        };

        // 8. nod (кивает головой)
        dict["nod"] = new AnimationClip
        {
            Name = "nod",
            FrameCount = 2,
            DelaysMs = new[] { 220, 220 },
            Frames = new[] { sit0, sit1 }
        };

        // 9. eat (кушает лакомство)
        dict["eat"] = new AnimationClip
        {
            Name = "eat",
            FrameCount = 2,
            DelaysMs = new[] { 220, 220 },
            Frames = new[] { sit0, love0 }
        };

        // 10. sleep (сон)
        dict["sleep"] = new AnimationClip
        {
            Name = "sleep",
            FrameCount = 2,
            DelaysMs = new[] { 800, 800 },
            Frames = new[] { sleep0, sleep1 }
        };

        // 11. drag, jump, shiver (в воздухе / перетаскивание курсором)
        dict["drag"] = new AnimationClip
        {
            Name = "drag",
            FrameCount = 2,
            DelaysMs = new[] { 250, 250 },
            Frames = new[] { drag0, drag1 }
        };
        dict["jump"] = dict["drag"];
        dict["shiver"] = dict["drag"];

        return dict;
    }

    #endregion

    #region Frame Rendering for 65x54 Desktop Cell (3/4 View)

    // Размещение внутри ячейки 65x54:
    // Ширина персонажа 24 -> X отступ = 20 (20..44, по центру 65)
    // Высота стоя 33 -> Y отступ = 18 (18..51, опирается на пол Y=51)
    // Высота сидя 30 -> Y отступ = 21 (21..51, опирается на пол Y=51)
    private const int DESKTOP_CELL_W = 65;
    private const int DESKTOP_CELL_H = 54;
    private const int DESKTOP_X = 20;
    private const int DESKTOP_SIT_Y = 21;
    private const int DESKTOP_STAND_Y = 18;

    public static BitmapSource RenderChibiSittingFrame(Bitmap skin, int frame)
    {
        int breathY = (frame == 1) ? -1 : 0;
        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_SIT_PARTS,
            SIT_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_SIT_Y,
            headDy: breathY,
            bodyDy: breathY);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiStandingFrame(Bitmap skin, int frame)
    {
        int breathY = (frame == 1) ? -1 : 0;
        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_STAND_PARTS,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y,
            headDy: breathY,
            bodyDy: breathY);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiJoyFrame(Bitmap skin, int frame)
    {
        // 0: присед, 1: взлет, 2: верхняя точка
        int jumpDy = frame switch
        {
            0 => 1,
            1 => -3,
            2 => -4,
            _ => 0
        };

        // В полете ручки приподняты вверх (zombie pose в 3/4)
        var joyParts = new Dictionary<string, PartDef>(Q_STAND_PARTS, StringComparer.OrdinalIgnoreCase);
        if (frame == 1 || frame == 2)
        {
            joyParts["rArmSide"] = new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 2, 14, 3, 10 }, 0, false, SIDE_SHADE, true, false);
            joyParts["rArmFront"] = new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 5, 14, 4, 10 }, 0, false, 1.0f, false, false);
            joyParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, 14, 3, 10 }, 0, false, 1.0f, false, false);
        }

        using var bmp = RenderChibi34ToBitmap(
            skin,
            joyParts,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y + jumpDy,
            blush: frame >= 1);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiWaveFrame(Bitmap skin, int frame)
    {
        var waveParts = new Dictionary<string, PartDef>(Q_STAND_PARTS, StringComparer.OrdinalIgnoreCase);
        // Машущая правая или левая ручка
        int armY = (frame == 1) ? 12 : 14;
        waveParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, armY, 4, 10 }, 0, false, 1.0f, false, false);

        using var bmp = RenderChibi34ToBitmap(
            skin,
            waveParts,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiSwayFrame(Bitmap skin, int offsetX)
    {
        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_SIT_PARTS,
            SIT_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X + offsetX,
            drawY: DESKTOP_SIT_Y);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiLoveFrame(Bitmap skin, int frame)
    {
        int breath = (frame == 1) ? -1 : 0;
        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_SIT_PARTS,
            SIT_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_SIT_Y,
            headDy: breath,
            bodyDy: breath,
            blush: true);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiSleepFrame(Bitmap skin, int frame)
    {
        int breath = (frame == 1) ? 1 : 0;
        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_SIT_PARTS,
            SIT_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_SIT_Y,
            headDy: breath,
            bodyDy: breath,
            sleepEyes: true);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiDragFrame(Bitmap skin, int frame)
    {
        // Персонажа подняли в воздух: ноги свисают, руки подняты вверх
        var dragParts = new Dictionary<string, PartDef>(Q_STAND_PARTS, StringComparer.OrdinalIgnoreCase);
        int legWiggle = (frame == 1) ? 1 : 0;

        dragParts["rArmSide"] = new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 2, 13, 3, 10 }, 0, false, SIDE_SHADE, true, false);
        dragParts["rArmFront"] = new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 5, 13, 4, 10 }, 0, false, 1.0f, false, false);
        dragParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, 13, 3, 10 }, 0, false, 1.0f, false, false);
        dragParts["rLegFront"] = new PartDef(new[] { 4, 20, 4, 12 }, new[] { 4, 36, 4, 12 }, new[] { 9 + legWiggle, 27, 5, 6 }, 0, false, 1.0f, false, false);
        dragParts["lLegFront"] = new PartDef(new[] { 20, 52, 4, 12 }, new[] { 4, 52, 4, 12 }, new[] { 14 - legWiggle, 27, 5, 6 }, 0, false, 1.0f, false, false);

        using var bmp = RenderChibi34ToBitmap(
            skin,
            dragParts,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: 15);

        return ToBitmapSource(bmp);
    }

    #endregion

    #region Helpers & GDI

    private static void SetupGraphics(Graphics g)
    {
        g.InterpolationMode = InterpolationMode.NearestNeighbor;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.SmoothingMode = SmoothingMode.None;
    }

    public static BitmapSource? LoadRawTextureSource(string filePath)
    {
        try
        {
            using var bmp = new Bitmap(filePath);
            return ToBitmapSource(bmp);
        }
        catch
        {
            return null;
        }
    }

    public static BitmapSource ToBitmapSource(Bitmap bitmap)
    {
        IntPtr hBitmap = bitmap.GetHbitmap();
        try
        {
            var source = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                IntPtr.Zero,
                System.Windows.Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            source.Freeze();
            return source;
        }
        finally
        {
            DeleteObject(hBitmap);
        }
    }

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    #endregion
}
