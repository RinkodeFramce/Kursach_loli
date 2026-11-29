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

    // 2. 3/4 сидячая поза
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

    // 3. Боковой ракурс (Side Right для вращения Spin)
    private static readonly Dictionary<string, PartDef> Q_SIDE_PARTS = new(StringComparer.OrdinalIgnoreCase)
    {
        { "bodySide",  new PartDef(new[] { 16, 20, 4, 12 }, new[] { 16, 36, 4, 12 }, new[] { 8, 17, 8, 10 }, 0, false, 1.0f, false, false) },
        { "rLegSide",  new PartDef(new[] { 0, 20, 4, 12 },  new[] { 0, 36, 4, 12 },  new[] { 9, 27, 6, 6 }, 0, false, 1.0f, false, false) },
        { "rArmSide",  new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 9, 17, 6, 10 }, 0, false, 1.0f, false, false) },
        { "headSide",  new PartDef(new[] { 0, 8, 8, 8 },    new[] { 32, 8, 8, 8 },   new[] { 4, 1, 16, 16 }, 0, false, 1.0f, false, false) },
        { "hatSide",   new PartDef(null,                    new[] { 32, 8, 8, 8 },   new[] { 3, 0, 18, 18 }, 0, false, 1.0f, false, true) }
    };

    private static readonly string[] SIDE_ORDER = { "bodySide", "rLegSide", "rArmSide", "headSide", "hatSide" };

    // 4. Вид сзади (Back для вращения Spin)
    private static readonly Dictionary<string, PartDef> Q_BACK_PARTS = new(StringComparer.OrdinalIgnoreCase)
    {
        { "lArmBack",  new PartDef(new[] { 44, 52, 4, 12 }, new[] { 60, 52, 4, 12 }, new[] { 5, 17, 4, 10 }, 0, false, 1.0f, false, false) },
        { "rArmBack",  new PartDef(new[] { 52, 20, 4, 12 }, new[] { 52, 36, 4, 12 }, new[] { 15, 17, 4, 10 }, 0, false, 1.0f, false, false) },
        { "lLegBack",  new PartDef(new[] { 28, 52, 4, 12 }, new[] { 12, 52, 4, 12 }, new[] { 7, 27, 5, 6 }, 0, false, 1.0f, false, false) },
        { "rLegBack",  new PartDef(new[] { 12, 20, 4, 12 }, new[] { 12, 36, 4, 12 }, new[] { 12, 27, 5, 6 }, 0, false, 1.0f, false, false) },
        { "bodyBack",  new PartDef(new[] { 32, 20, 8, 12 }, new[] { 32, 36, 8, 12 }, new[] { 7, 17, 10, 10 }, 0, false, 1.0f, false, false) },
        { "headBack",  new PartDef(new[] { 24, 8, 8, 8 },   new[] { 56, 8, 8, 8 },   new[] { 4, 1, 16, 16 }, 0, false, 1.0f, false, false) },
        { "hatBack",   new PartDef(null,                    new[] { 56, 8, 8, 8 },   new[] { 3, 0, 18, 18 }, 0, false, 1.0f, false, true) }
    };

    private static readonly string[] BACK_ORDER = { "lLegBack", "rLegBack", "bodyBack", "lArmBack", "rArmBack", "headBack", "hatBack" };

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

    public static uint[] MirrorCanvasHorizontal(uint[] canvas, int w, int h)
    {
        uint[] mirrored = new uint[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                mirrored[y * w + (w - 1 - x)] = canvas[y * w + x];
            }
        }
        return mirrored;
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
        bool sleepEyes = false,
        bool mirrorHorizontal = false,
        Action<uint[], int, int>? decorator = null)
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

            // Проверка границ скина (для старых 64x32 скинов без нижних конечностей)
            if (sx + sw > skinW || sy + sh > skinH)
            {
                // Для левой руки/ноги на 64x32 используем зеркальную правую
                if (sy >= 32 && skinH <= 32)
                {
                    sy -= 32;
                }
                else
                {
                    continue;
                }
            }

            bool hasOver = (p.Over != null && p.Base != null);
            int ox = hasOver ? p.Over![0] : 0;
            int oy = hasOver ? p.Over![1] : 0;
            if (hasOver && (ox + sw > skinW || oy + sh > skinH))
                hasOver = false;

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

                    if (px < 0 || px >= skinW || py < 0 || py >= skinH) continue;

                    uint basePx = (uint)skinPixels[py * skinW + px];
                    byte a = (byte)((basePx >> 24) & 0xFF);
                    byte r = (byte)((basePx >> 16) & 0xFF);
                    byte g = (byte)((basePx >> 8) & 0xFF);
                    byte b = (byte)(basePx & 0xFF);

                    if (hasOver)
                    {
                        int opx = ox + st[Ot];
                        int opy = oy + fr[Et];
                        if (opx >= 0 && opx < skinW && opy >= 0 && opy < skinH)
                        {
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

        // Если запрошено отзеркаливание холста (4/3 View)
        if (mirrorHorizontal)
        {
            canvas = MirrorCanvasHorizontal(canvas, canvasW, canvasH);
        }

        // Пользовательский пиксельный декоратор (предметы, частицы, короны)
        decorator?.Invoke(canvas, canvasW, canvasH);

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
                    byte nr = (byte)Math.Min(255, er + 50);
                    byte ng = (byte)Math.Max(0, eg - 25);
                    byte nb = (byte)Math.Min(255, eb + 20);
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
        bool mirrorHorizontal = false,
        Action<uint[], int, int>? decorator = null,
        int scale = 1)
    {
        uint[] raw = RenderRaw34(skin, parts, order, CHIBI_GRID_W, CHIBI_GRID_H, 0, 0, headDy, bodyDy, blush, sleepEyes, mirrorHorizontal, decorator);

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

    #region Pixel Decorators (Предметы и Эффекты)

    public static void DrawPixel(uint[] canvas, int w, int h, int x, int y, uint color)
    {
        if (x >= 0 && x < w && y >= 0 && y < h)
        {
            uint a = (color >> 24) & 0xFF;
            if (a == 255)
            {
                canvas[y * w + x] = color;
            }
            else if (a > 0)
            {
                uint ex = canvas[y * w + x];
                byte ea = (byte)((ex >> 24) & 0xFF);
                if (ea == 0)
                {
                    canvas[y * w + x] = color;
                }
                else
                {
                    byte er = (byte)((ex >> 16) & 0xFF);
                    byte eg = (byte)((ex >> 8) & 0xFF);
                    byte eb = (byte)(ex & 0xFF);
                    byte nr = (byte)((color >> 16) & 0xFF);
                    byte ng = (byte)((color >> 8) & 0xFF);
                    byte nb = (byte)(color & 0xFF);
                    float s = a / 255f;
                    byte fr = (byte)(er + (nr - er) * s);
                    byte fg = (byte)(eg + (ng - eg) * s);
                    byte fb = (byte)(eb + (nb - eb) * s);
                    canvas[y * w + x] = 0xFF000000 | ((uint)fr << 16) | ((uint)fg << 8) | fb;
                }
            }
        }
    }

    public static void DrawSparkleStar(uint[] canvas, int w, int h, int cx, int cy, uint starColor = 0xFFFFD700)
    {
        DrawPixel(canvas, w, h, cx, cy, 0xFFFFFFFF);
        DrawPixel(canvas, w, h, cx - 1, cy, starColor);
        DrawPixel(canvas, w, h, cx + 1, cy, starColor);
        DrawPixel(canvas, w, h, cx, cy - 1, starColor);
        DrawPixel(canvas, w, h, cx, cy + 1, starColor);
    }

    public static void DrawHeart(uint[] canvas, int w, int h, int cx, int cy, uint color = 0xFFFF4081)
    {
        // Пиксельное сердечко 5x4
        DrawPixel(canvas, w, h, cx - 1, cy - 1, color);
        DrawPixel(canvas, w, h, cx + 1, cy - 1, color);

        DrawPixel(canvas, w, h, cx - 2, cy, color);
        DrawPixel(canvas, w, h, cx - 1, cy, 0xFFFFFFFF); // Блик
        DrawPixel(canvas, w, h, cx, cy, color);
        DrawPixel(canvas, w, h, cx + 1, cy, color);
        DrawPixel(canvas, w, h, cx + 2, cy, color);

        DrawPixel(canvas, w, h, cx - 1, cy + 1, color);
        DrawPixel(canvas, w, h, cx, cy + 1, color);
        DrawPixel(canvas, w, h, cx + 1, cy + 1, color);

        DrawPixel(canvas, w, h, cx, cy + 2, color);
    }

    public static void DrawGoldenApple(uint[] canvas, int w, int h, int cx, int cy)
    {
        // 4x4 золотое яблочко
        uint gold1 = 0xFFFFD700;
        uint gold2 = 0xFFFFA000;
        uint leaf = 0xFF00E676;
        uint stem = 0xFF6D4C41;

        DrawPixel(canvas, w, h, cx + 1, cy - 2, leaf);
        DrawPixel(canvas, w, h, cx, cy - 1, stem);

        DrawPixel(canvas, w, h, cx - 1, cy, gold1);
        DrawPixel(canvas, w, h, cx, cy, 0xFFFFFFFF); // Блик
        DrawPixel(canvas, w, h, cx + 1, cy, gold1);
        DrawPixel(canvas, w, h, cx + 2, cy, gold2);

        DrawPixel(canvas, w, h, cx - 1, cy + 1, gold1);
        DrawPixel(canvas, w, h, cx, cy + 1, gold1);
        DrawPixel(canvas, w, h, cx + 1, cy + 1, gold2);
        DrawPixel(canvas, w, h, cx + 2, cy + 1, gold2);

        DrawPixel(canvas, w, h, cx, cy + 2, gold2);
        DrawPixel(canvas, w, h, cx + 1, cy + 2, gold2);
    }

    public static void DrawPotionBottle(uint[] canvas, int w, int h, int cx, int cy, uint liquidColor = 0xFFFF4081)
    {
        // Зелье в колбе
        uint cork = 0xFF8D6E63;
        uint glass = 0xAAFFFFFF;

        DrawPixel(canvas, w, h, cx, cy - 2, cork);
        DrawPixel(canvas, w, h, cx, cy - 1, glass);

        DrawPixel(canvas, w, h, cx - 1, cy, glass);
        DrawPixel(canvas, w, h, cx, cy, liquidColor);
        DrawPixel(canvas, w, h, cx + 1, cy, glass);

        DrawPixel(canvas, w, h, cx - 1, cy + 1, liquidColor);
        DrawPixel(canvas, w, h, cx, cy + 1, 0xFFFFFFFF); // Блик
        DrawPixel(canvas, w, h, cx + 1, cy + 1, liquidColor);

        DrawPixel(canvas, w, h, cx, cy + 2, glass);
    }

    public static void DrawTotemOfUndying(uint[] canvas, int w, int h, int cx, int cy)
    {
        // Тотем бессмертия
        uint gold = 0xFFFFD700;
        uint darkGold = 0xFFC68A00;
        uint eye = 0xFF00E676; // Изумрудные глаза

        // Голова тотема
        DrawPixel(canvas, w, h, cx - 1, cy, gold);
        DrawPixel(canvas, w, h, cx, cy, gold);
        DrawPixel(canvas, w, h, cx + 1, cy, gold);

        DrawPixel(canvas, w, h, cx - 1, cy + 1, eye);
        DrawPixel(canvas, w, h, cx, cy + 1, gold);
        DrawPixel(canvas, w, h, cx + 1, cy + 1, eye);

        // Крылья/руки
        DrawPixel(canvas, w, h, cx - 2, cy + 2, gold);
        DrawPixel(canvas, w, h, cx - 1, cy + 2, darkGold);
        DrawPixel(canvas, w, h, cx, cy + 2, gold);
        DrawPixel(canvas, w, h, cx + 1, cy + 2, darkGold);
        DrawPixel(canvas, w, h, cx + 2, cy + 2, gold);

        // Основание
        DrawPixel(canvas, w, h, cx, cy + 3, gold);
        DrawPixel(canvas, w, h, cx, cy + 4, darkGold);
    }

    public static void DrawLevelUpCrown(uint[] canvas, int w, int h, int cx, int cy)
    {
        // Золотая корона победы
        uint gold = 0xFFFFD700;
        uint gem = 0xFFFF1744;

        DrawPixel(canvas, w, h, cx - 2, cy, gold);
        DrawPixel(canvas, w, h, cx, cy, gem);
        DrawPixel(canvas, w, h, cx + 2, cy, gold);

        DrawPixel(canvas, w, h, cx - 2, cy + 1, gold);
        DrawPixel(canvas, w, h, cx - 1, cy + 1, gold);
        DrawPixel(canvas, w, h, cx, cy + 1, gold);
        DrawPixel(canvas, w, h, cx + 1, cy + 1, gold);
        DrawPixel(canvas, w, h, cx + 2, cy + 1, gold);
    }

    #endregion

    #region Public Preview Renderers (Гардероб и инспектор)

    public static BitmapSource? RenderChibiPreview(Bitmap skin, bool isMirrored = false)
    {
        if (skin == null) return null;

        try
        {
            using var bmp = RenderChibi34ToBitmap(
                skin,
                Q_STAND_PARTS,
                STAND_ORDER,
                outW: 144,
                outH: 198,
                drawX: 0,
                drawY: 0,
                mirrorHorizontal: isMirrored,
                scale: 6);

            return ToBitmapSource(bmp);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка рендера 3/4 превью: {ex.Message}");
            return null;
        }
    }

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

    private const int DESKTOP_CELL_W = 65;
    private const int DESKTOP_CELL_H = 54;
    private const int DESKTOP_X = 20;
    private const int DESKTOP_SIT_Y = 21;
    private const int DESKTOP_STAND_Y = 18;

    /// <summary>
    /// Генерирует ВСЕ 24+ анимации для рабочего стола в аутентичном 3/4 View ракурсе
    /// </summary>
    public static Dictionary<string, AnimationClip> GenerateSkinAnimationClips(Bitmap skin)
    {
        var dict = new Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);
        if (skin == null) return dict;

        // Базовые кадры
        var sit0 = RenderChibiSittingFrame(skin, 0);
        var sit1 = RenderChibiSittingFrame(skin, 1);
        var stand0 = RenderChibiStandingFrame(skin, 0);
        var stand1 = RenderChibiStandingFrame(skin, 1);

        // 1. sit (сидит)
        dict["sit"] = new AnimationClip
        {
            Name = "sit",
            FrameCount = 2,
            DelaysMs = new[] { 600, 600 },
            Frames = new[] { sit0, sit1 }
        };

        // 2. idle
        dict["idle"] = new AnimationClip
        {
            Name = "idle",
            FrameCount = 2,
            DelaysMs = new[] { 500, 500 },
            Frames = new[] { stand0, stand1 }
        };

        // 3. standtall (потянуться)
        dict["standtall"] = new AnimationClip
        {
            Name = "standtall",
            FrameCount = 4,
            DelaysMs = new[] { 250, 450, 450, 280 },
            Frames = new[]
            {
                sit0,
                RenderChibiStretchFrame(skin, 0),
                RenderChibiStretchFrame(skin, 1),
                stand0
            }
        };

        // 4. wave (помахать ручкой)
        dict["wave"] = new AnimationClip
        {
            Name = "wave",
            FrameCount = 4,
            DelaysMs = new[] { 220, 220, 220, 220 },
            Frames = new[]
            {
                RenderChibiWaveFrame(skin, 0),
                RenderChibiWaveFrame(skin, 1),
                RenderChibiWaveFrame(skin, 0),
                stand0
            }
        };

        // 5. sulk (засмущаться)
        dict["sulk"] = new AnimationClip
        {
            Name = "sulk",
            FrameCount = 3,
            DelaysMs = new[] { 350, 450, 350 },
            Frames = new[]
            {
                RenderChibiSulkFrame(skin, 0),
                RenderChibiSulkFrame(skin, 1),
                RenderChibiSulkFrame(skin, 0)
            }
        };

        // 6. nod (кивнуть)
        dict["nod"] = new AnimationClip
        {
            Name = "nod",
            FrameCount = 5,
            DelaysMs = new[] { 200, 240, 180, 240, 260 },
            Frames = new[]
            {
                RenderChibiNodFrame(skin, 0),
                RenderChibiNodFrame(skin, 1),
                RenderChibiNodFrame(skin, 0),
                RenderChibiNodFrame(skin, 1),
                RenderChibiNodFrame(skin, 0)
            }
        };

        // 7. eat (кушать)
        dict["eat"] = new AnimationClip
        {
            Name = "eat",
            FrameCount = 4,
            DelaysMs = new[] { 220, 240, 240, 220 },
            Frames = new[]
            {
                RenderChibiEatFrame(skin, 0),
                RenderChibiEatFrame(skin, 1),
                RenderChibiEatFrame(skin, 2),
                RenderChibiEatFrame(skin, 3)
            }
        };

        // 8. love (мурчит / сердечки)
        dict["love"] = new AnimationClip
        {
            Name = "love",
            FrameCount = 4,
            DelaysMs = new[] { 250, 400, 400, 250 },
            Frames = new[]
            {
                RenderChibiLoveFrame(skin, 0),
                RenderChibiLoveFrame(skin, 1),
                RenderChibiLoveFrame(skin, 0),
                sit0
            }
        };

        // 9. happysway (покачивание)
        dict["happysway"] = new AnimationClip
        {
            Name = "happysway",
            FrameCount = 4,
            DelaysMs = new[] { 280, 280, 280, 280 },
            Frames = new[]
            {
                RenderChibiSwayFrame(skin, -2),
                sit0,
                RenderChibiSwayFrame(skin, 2),
                sit1
            }
        };

        // 10. joy (радость)
        dict["joy"] = new AnimationClip
        {
            Name = "joy",
            FrameCount = 4,
            DelaysMs = new[] { 160, 240, 240, 160 },
            Frames = new[]
            {
                RenderChibiJoyFrame(skin, 0),
                RenderChibiJoyFrame(skin, 1),
                RenderChibiJoyFrame(skin, 2),
                stand0
            }
        };

        // 11. bounce (прыжки на месте)
        dict["bounce"] = new AnimationClip
        {
            Name = "bounce",
            FrameCount = 4,
            DelaysMs = new[] { 140, 180, 220, 140 },
            Frames = new[]
            {
                RenderChibiBounceFrame(skin, 0),
                RenderChibiBounceFrame(skin, 1),
                RenderChibiBounceFrame(skin, 2),
                RenderChibiBounceFrame(skin, 3)
            }
        };

        // 12. spin (покружиться на 360°)
        dict["spin"] = new AnimationClip
        {
            Name = "spin",
            FrameCount = 6,
            DelaysMs = new[] { 130, 130, 130, 130, 130, 130 },
            Frames = new[]
            {
                RenderChibiSpinFrame(skin, 0),
                RenderChibiSpinFrame(skin, 1),
                RenderChibiSpinFrame(skin, 2),
                RenderChibiSpinFrame(skin, 3),
                RenderChibiSpinFrame(skin, 4),
                RenderChibiSpinFrame(skin, 5)
            }
        };

        // 13. dance (танец под музыку)
        dict["dance"] = new AnimationClip
        {
            Name = "dance",
            FrameCount = 4,
            DelaysMs = new[] { 220, 220, 220, 220 },
            Frames = new[]
            {
                RenderChibiDanceFrame(skin, 0),
                RenderChibiDanceFrame(skin, 1),
                RenderChibiDanceFrame(skin, 2),
                RenderChibiDanceFrame(skin, 3)
            }
        };

        // 14. clap (аплодисменты)
        dict["clap"] = new AnimationClip
        {
            Name = "clap",
            FrameCount = 4,
            DelaysMs = new[] { 200, 180, 180, 200 },
            Frames = new[]
            {
                RenderChibiClapFrame(skin, 0),
                RenderChibiClapFrame(skin, 1),
                RenderChibiClapFrame(skin, 2),
                RenderChibiClapFrame(skin, 3)
            }
        };

        // 15. spotlight (в центре внимания)
        dict["spotlight"] = new AnimationClip
        {
            Name = "spotlight",
            FrameCount = 4,
            DelaysMs = new[] { 350, 400, 350, 350 },
            Frames = new[]
            {
                RenderChibiSpotlightFrame(skin, 0),
                RenderChibiSpotlightFrame(skin, 1),
                RenderChibiSpotlightFrame(skin, 2),
                RenderChibiSpotlightFrame(skin, 3)
            }
        };

        // 16. bow (поклон)
        dict["bow"] = new AnimationClip
        {
            Name = "bow",
            FrameCount = 4,
            DelaysMs = new[] { 240, 400, 400, 280 },
            Frames = new[]
            {
                RenderChibiBowFrame(skin, 0),
                RenderChibiBowFrame(skin, 1),
                RenderChibiBowFrame(skin, 2),
                RenderChibiBowFrame(skin, 3)
            }
        };

        // 17. cheer (поддержка / флажок)
        dict["cheer"] = new AnimationClip
        {
            Name = "cheer",
            FrameCount = 4,
            DelaysMs = new[] { 180, 220, 220, 180 },
            Frames = new[]
            {
                RenderChibiCheerFrame(skin, 0),
                RenderChibiCheerFrame(skin, 1),
                RenderChibiCheerFrame(skin, 2),
                RenderChibiCheerFrame(skin, 3)
            }
        };

        // 18. celebrate (праздник / конфетти)
        dict["celebrate"] = new AnimationClip
        {
            Name = "celebrate",
            FrameCount = 4,
            DelaysMs = new[] { 180, 240, 240, 180 },
            Frames = new[]
            {
                RenderChibiCelebrateFrame(skin, 0),
                RenderChibiCelebrateFrame(skin, 1),
                RenderChibiCelebrateFrame(skin, 2),
                RenderChibiCelebrateFrame(skin, 3)
            }
        };

        // 19. piglindance (танец пиглина)
        dict["piglindance"] = new AnimationClip
        {
            Name = "piglindance",
            FrameCount = 4,
            DelaysMs = new[] { 240, 240, 240, 240 },
            Frames = new[]
            {
                RenderChibiPiglinDanceFrame(skin, 0),
                RenderChibiPiglinDanceFrame(skin, 1),
                RenderChibiPiglinDanceFrame(skin, 2),
                RenderChibiPiglinDanceFrame(skin, 3)
            }
        };

        // 20. drinkpotion (выпить зелье)
        dict["drinkpotion"] = new AnimationClip
        {
            Name = "drinkpotion",
            FrameCount = 4,
            DelaysMs = new[] { 260, 320, 350, 280 },
            Frames = new[]
            {
                RenderChibiDrinkPotionFrame(skin, 0),
                RenderChibiDrinkPotionFrame(skin, 1),
                RenderChibiDrinkPotionFrame(skin, 2),
                RenderChibiDrinkPotionFrame(skin, 3)
            }
        };

        // 21. totem (тотем бессмертия)
        dict["totem"] = new AnimationClip
        {
            Name = "totem",
            FrameCount = 4,
            DelaysMs = new[] { 280, 350, 420, 300 },
            Frames = new[]
            {
                RenderChibiTotemFrame(skin, 0),
                RenderChibiTotemFrame(skin, 1),
                RenderChibiTotemFrame(skin, 2),
                RenderChibiTotemFrame(skin, 3)
            }
        };

        // 22. goldenapple (золотое яблоко)
        dict["goldenapple"] = new AnimationClip
        {
            Name = "goldenapple",
            FrameCount = 4,
            DelaysMs = new[] { 260, 300, 350, 280 },
            Frames = new[]
            {
                RenderChibiGoldenAppleFrame(skin, 0),
                RenderChibiGoldenAppleFrame(skin, 1),
                RenderChibiGoldenAppleFrame(skin, 2),
                RenderChibiGoldenAppleFrame(skin, 3)
            }
        };

        // 23. levelup (триумф / новый уровень)
        dict["levelup"] = new AnimationClip
        {
            Name = "levelup",
            FrameCount = 4,
            DelaysMs = new[] { 180, 280, 380, 250 },
            Frames = new[]
            {
                RenderChibiLevelUpFrame(skin, 0),
                RenderChibiLevelUpFrame(skin, 1),
                RenderChibiLevelUpFrame(skin, 2),
                RenderChibiLevelUpFrame(skin, 3)
            }
        };

        // 24. rainbowgallop (радужный бег)
        dict["rainbowgallop"] = new AnimationClip
        {
            Name = "rainbowgallop",
            FrameCount = 4,
            DelaysMs = new[] { 130, 130, 130, 130 },
            Frames = new[]
            {
                RenderChibiRainbowGallopFrame(skin, 0),
                RenderChibiRainbowGallopFrame(skin, 1),
                RenderChibiRainbowGallopFrame(skin, 2),
                RenderChibiRainbowGallopFrame(skin, 3)
            }
        };

        // 25. sleep (сон)
        dict["sleep"] = new AnimationClip
        {
            Name = "sleep",
            FrameCount = 2,
            DelaysMs = new[] { 800, 800 },
            Frames = new[]
            {
                RenderChibiSleepFrame(skin, 0),
                RenderChibiSleepFrame(skin, 1)
            }
        };

        // 26. drag (перетаскивание курсором в воздухе)
        dict["drag"] = new AnimationClip
        {
            Name = "drag",
            FrameCount = 2,
            DelaysMs = new[] { 250, 250 },
            Frames = new[]
            {
                RenderChibiDragFrame(skin, 0),
                RenderChibiDragFrame(skin, 1)
            }
        };
        dict["jump"] = dict["drag"];
        dict["shiver"] = dict["drag"];

        return dict;
    }

    #endregion

    #region Frame Rendering Methods (3/4 View)

    public static BitmapSource RenderChibiSittingFrame(Bitmap skin, int frame)
    {
        int breathY = (frame == 1) ? 1 : 0;
        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_SIT_PARTS,
            SIT_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_SIT_Y + breathY,
            headDy: 0,
            bodyDy: 0);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiStandingFrame(Bitmap skin, int frame)
    {
        int breathY = (frame == 1) ? 1 : 0;
        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_STAND_PARTS,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y + breathY,
            headDy: 0,
            bodyDy: 0);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiStretchFrame(Bitmap skin, int frame)
    {
        var stretchParts = new Dictionary<string, PartDef>(Q_STAND_PARTS, StringComparer.OrdinalIgnoreCase);
        int armY = (frame == 1) ? 11 : 13;
        stretchParts["rArmSide"] = new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 2, armY, 3, 10 }, 0, false, SIDE_SHADE, true, false);
        stretchParts["rArmFront"] = new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 5, armY, 4, 10 }, 0, false, 1.0f, false, false);
        stretchParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, armY, 3, 10 }, 0, false, 1.0f, false, false);

        using var bmp = RenderChibi34ToBitmap(
            skin,
            stretchParts,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y,
            headDy: 0,
            bodyDy: 0,
            blush: frame == 1,
            sleepEyes: frame == 1);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiJoyFrame(Bitmap skin, int frame)
    {
        int jumpDy = frame switch
        {
            0 => 1,
            1 => -3,
            2 => -4,
            _ => 0
        };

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

    public static BitmapSource RenderChibiBounceFrame(Bitmap skin, int frame)
    {
        int dy = frame switch
        {
            0 => 2,   // Присед перед прыжком
            1 => -2,  // Взлет
            2 => -4,  // Верхняя точка
            _ => 0    // Приземление
        };

        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_STAND_PARTS,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y + dy,
            blush: frame == 2);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiSpinFrame(Bitmap skin, int step)
    {
        Bitmap bmp;
        switch (step)
        {
            case 0: // 3/4 Вправо
            case 5:
                bmp = RenderChibi34ToBitmap(skin, Q_STAND_PARTS, STAND_ORDER, DESKTOP_CELL_W, DESKTOP_CELL_H, DESKTOP_X, DESKTOP_STAND_Y);
                break;
            case 1: // Бок Вправо
                bmp = RenderChibi34ToBitmap(skin, Q_SIDE_PARTS, SIDE_ORDER, DESKTOP_CELL_W, DESKTOP_CELL_H, DESKTOP_X, DESKTOP_STAND_Y);
                break;
            case 2: // Спина
                bmp = RenderChibi34ToBitmap(skin, Q_BACK_PARTS, BACK_ORDER, DESKTOP_CELL_W, DESKTOP_CELL_H, DESKTOP_X, DESKTOP_STAND_Y);
                break;
            case 3: // Бок Влево (отзеркаленный бок)
                bmp = RenderChibi34ToBitmap(skin, Q_SIDE_PARTS, SIDE_ORDER, DESKTOP_CELL_W, DESKTOP_CELL_H, DESKTOP_X, DESKTOP_STAND_Y, mirrorHorizontal: true);
                break;
            case 4: // 3/4 Влево (отзеркаленный 3/4)
                bmp = RenderChibi34ToBitmap(skin, Q_STAND_PARTS, STAND_ORDER, DESKTOP_CELL_W, DESKTOP_CELL_H, DESKTOP_X, DESKTOP_STAND_Y, mirrorHorizontal: true);
                break;
            default:
                bmp = RenderChibi34ToBitmap(skin, Q_STAND_PARTS, STAND_ORDER, DESKTOP_CELL_W, DESKTOP_CELL_H, DESKTOP_X, DESKTOP_STAND_Y);
                break;
        }

        using (bmp)
        {
            return ToBitmapSource(bmp);
        }
    }

    public static BitmapSource RenderChibiWaveFrame(Bitmap skin, int frame)
    {
        var waveParts = new Dictionary<string, PartDef>(Q_STAND_PARTS, StringComparer.OrdinalIgnoreCase);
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

    public static BitmapSource RenderChibiDanceFrame(Bitmap skin, int frame)
    {
        int offsetX = (frame == 0 || frame == 1) ? -1 : 1;
        int hopY = (frame % 2 == 1) ? -2 : 0;

        var danceParts = new Dictionary<string, PartDef>(Q_STAND_PARTS, StringComparer.OrdinalIgnoreCase);
        if (frame == 0 || frame == 1)
        {
            // Левая рука вверх, правая вниз
            danceParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, 13, 3, 10 }, 0, false, 1.0f, false, false);
            danceParts["rLegSide"] = new PartDef(new[] { 0, 20, 4, 12 }, new[] { 0, 36, 4, 12 }, new[] { 5, 26, 4, 6 }, 0, false, SIDE_SHADE, true, false);
            danceParts["rLegFront"] = new PartDef(new[] { 4, 20, 4, 12 }, new[] { 4, 36, 4, 12 }, new[] { 9, 26, 5, 6 }, 0, false, 1.0f, false, false);
        }
        else
        {
            // Правая рука вверх, левая вниз
            danceParts["rArmSide"] = new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 2, 13, 3, 10 }, 0, false, SIDE_SHADE, true, false);
            danceParts["rArmFront"] = new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 5, 13, 4, 10 }, 0, false, 1.0f, false, false);
            danceParts["lLegSideHid"] = new PartDef(new[] { 16, 52, 4, 12 }, new[] { 0, 52, 4, 12 }, new[] { 10, 26, 4, 6 }, 0, false, SIDE_SHADE, true, false);
            danceParts["lLegFront"] = new PartDef(new[] { 20, 52, 4, 12 }, new[] { 4, 52, 4, 12 }, new[] { 14, 26, 5, 6 }, 0, false, 1.0f, false, false);
        }

        using var bmp = RenderChibi34ToBitmap(
            skin,
            danceParts,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X + offsetX,
            drawY: DESKTOP_STAND_Y + hopY,
            headDy: 0,
            bodyDy: 0,
            blush: true,
            decorator: (canvas, w, h) =>
            {
                int noteX = (frame % 2 == 0) ? 2 : 21;
                DrawSparkleStar(canvas, w, h, noteX, 8, (frame % 2 == 0) ? 0xFFFF4081 : 0xFF00E5FF);
            });

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiClapFrame(Bitmap skin, int frame)
    {
        var clapParts = new Dictionary<string, PartDef>(Q_STAND_PARTS, StringComparer.OrdinalIgnoreCase);
        bool handsTogether = (frame == 1 || frame == 3);

        if (handsTogether)
        {
            // Руки вытянуты вперед и сведены перед грудью для хлопка
            clapParts["rArmSide"] = new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 6, 17, 3, 8 }, 0, false, SIDE_SHADE, true, false);
            clapParts["rArmFront"] = new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 8, 17, 4, 8 }, 0, false, 1.0f, false, false);
            clapParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 13, 17, 4, 8 }, 0, false, 1.0f, false, false);
        }
        else
        {
            // Руки широко разведены для замаха
            clapParts["rArmSide"] = new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 1, 16, 3, 9 }, 0, false, SIDE_SHADE, true, false);
            clapParts["rArmFront"] = new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 3, 16, 4, 9 }, 0, false, 1.0f, false, false);
            clapParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 20, 16, 4, 9 }, 0, false, 1.0f, false, false);
        }

        using var bmp = RenderChibi34ToBitmap(
            skin,
            clapParts,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y,
            blush: true,
            decorator: (canvas, w, h) =>
            {
                if (handsTogether)
                {
                    DrawSparkleStar(canvas, w, h, 12, 20, 0xFFFFD700);
                    DrawPixel(canvas, w, h, 10, 18, 0xFFFFFFFF);
                    DrawPixel(canvas, w, h, 14, 18, 0xFFFFFFFF);
                }
            });

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiSpotlightFrame(Bitmap skin, int frame)
    {
        int headTilt = (frame == 1) ? 1 : 0;
        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_STAND_PARTS,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y,
            headDy: headTilt,
            blush: true,
            decorator: (canvas, w, h) =>
            {
                // Сияющая звездочка у глазок
                if (frame == 1 || frame == 2)
                {
                    DrawSparkleStar(canvas, w, h, 19, 7, 0xFFFFFFFF);
                    DrawSparkleStar(canvas, w, h, 4, 12, 0xFFFFD700);
                }
            });

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiBowFrame(Bitmap skin, int frame)
    {
        int headDip = frame switch
        {
            1 => 2,
            2 => 4,
            3 => 1,
            _ => 0
        };
        int bodyDip = frame switch
        {
            1 => 1,
            2 => 2,
            _ => 0
        };

        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_STAND_PARTS,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y,
            headDy: headDip,
            bodyDy: bodyDip,
            blush: frame >= 2,
            sleepEyes: frame == 2);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiCheerFrame(Bitmap skin, int frame)
    {
        int jumpDy = (frame == 1 || frame == 2) ? -3 : 0;
        var cheerParts = new Dictionary<string, PartDef>(Q_STAND_PARTS, StringComparer.OrdinalIgnoreCase);

        int armY = (frame % 2 == 1) ? 13 : 15;
        cheerParts["rArmFront"] = new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 4, armY, 4, 10 }, 0, false, 1.0f, false, false);
        cheerParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, armY, 3, 10 }, 0, false, 1.0f, false, false);

        using var bmp = RenderChibi34ToBitmap(
            skin,
            cheerParts,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y + jumpDy,
            blush: true,
            decorator: (canvas, w, h) =>
            {
                if (frame >= 1)
                {
                    DrawSparkleStar(canvas, w, h, 2, 8, 0xFFFF80AB);
                    DrawSparkleStar(canvas, w, h, 21, 8, 0xFFFFD700);
                }
            });

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiCelebrateFrame(Bitmap skin, int frame)
    {
        int jumpDy = (frame == 1 || frame == 2) ? -4 : 0;

        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_STAND_PARTS,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y + jumpDy,
            blush: true,
            decorator: (canvas, w, h) =>
            {
                // Конфетти
                uint[] colors = { 0xFFFF4081, 0xFFFFD700, 0xFF00E5FF, 0xFF76FF03, 0xFFFFFFFF };
                DrawPixel(canvas, w, h, 3, 4 + frame, colors[0]);
                DrawPixel(canvas, w, h, 7, 2 + frame, colors[1]);
                DrawPixel(canvas, w, h, 18, 3 + frame, colors[2]);
                DrawPixel(canvas, w, h, 22, 5 + frame, colors[3]);
                DrawSparkleStar(canvas, w, h, 12, 2, colors[4]);
            });

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiPiglinDanceFrame(Bitmap skin, int frame)
    {
        int offX = (frame == 0 || frame == 1) ? -1 : 1;
        int bob = (frame % 2 == 1) ? -1 : 0;

        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_STAND_PARTS,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X + offX,
            drawY: DESKTOP_STAND_Y + bob,
            headDy: bob);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiDrinkPotionFrame(Bitmap skin, int frame)
    {
        int potionY = frame switch
        {
            0 => 20, // В руке у груди
            1 => 16, // Поднимает ко рту
            2 => 14, // Пьет
            _ => 20
        };

        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_STAND_PARTS,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y,
            headDy: (frame == 2) ? -1 : 0,
            blush: frame >= 1,
            decorator: (canvas, w, h) =>
            {
                DrawPotionBottle(canvas, w, h, 14, potionY, 0xFFFF4081);
                if (frame == 2)
                {
                    // Пузырьки зелья
                    DrawPixel(canvas, w, h, 12, 10, 0xCCFF80AB);
                    DrawPixel(canvas, w, h, 15, 8, 0xCCFFFFFF);
                }
            });

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiTotemFrame(Bitmap skin, int frame)
    {
        int totemY = (frame == 1 || frame == 2) ? 2 : 16; // Поднят высоко над головой
        int floatDy = frame switch
        {
            1 => -2,
            2 => -4,
            3 => -1,
            _ => 0
        };

        var totemParts = new Dictionary<string, PartDef>(Q_STAND_PARTS, StringComparer.OrdinalIgnoreCase);
        if (frame >= 1)
        {
            totemParts["rArmSide"] = new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 2, 12, 3, 10 }, 0, false, SIDE_SHADE, true, false);
            totemParts["rArmFront"] = new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 5, 12, 4, 10 }, 0, false, 1.0f, false, false);
            totemParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, 12, 3, 10 }, 0, false, 1.0f, false, false);
        }

        using var bmp = RenderChibi34ToBitmap(
            skin,
            totemParts,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y + floatDy,
            blush: true,
            decorator: (canvas, w, h) =>
            {
                DrawTotemOfUndying(canvas, w, h, 12, totemY);
                if (frame >= 1)
                {
                    // Магическое золотое и изумрудное кольцо частиц
                    DrawSparkleStar(canvas, w, h, 2, 8, 0xFF00E676);
                    DrawSparkleStar(canvas, w, h, 22, 8, 0xFFFFD700);
                    DrawSparkleStar(canvas, w, h, 4, 22, 0xFFFFD700);
                    DrawSparkleStar(canvas, w, h, 20, 22, 0xFF00E676);
                    if (frame == 2)
                    {
                        DrawPixel(canvas, w, h, 8, 1, 0xFFFFFF00);
                        DrawPixel(canvas, w, h, 16, 1, 0xFF00E676);
                    }
                }
            });

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiGoldenAppleFrame(Bitmap skin, int frame)
    {
        int appleY = (frame == 1 || frame == 2) ? 16 : 20;

        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_STAND_PARTS,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y,
            headDy: (frame == 2) ? 1 : 0,
            blush: true,
            decorator: (canvas, w, h) =>
            {
                DrawGoldenApple(canvas, w, h, 13, appleY);
                if (frame == 2)
                {
                    DrawSparkleStar(canvas, w, h, 18, 14, 0xFFFFD700);
                    DrawSparkleStar(canvas, w, h, 7, 14, 0xFFFFD700);
                }
            });

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiLevelUpFrame(Bitmap skin, int frame)
    {
        int jumpDy = frame switch
        {
            0 => 1,
            1 => -3,
            2 => -5, // Максимальный прыжок
            _ => 0
        };

        var lvlParts = new Dictionary<string, PartDef>(Q_STAND_PARTS, StringComparer.OrdinalIgnoreCase);
        if (frame >= 1)
        {
            lvlParts["rArmFront"] = new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 4, 13, 4, 10 }, 0, false, 1.0f, false, false);
            lvlParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, 13, 3, 10 }, 0, false, 1.0f, false, false);
        }

        using var bmp = RenderChibi34ToBitmap(
            skin,
            lvlParts,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y + jumpDy,
            blush: true,
            decorator: (canvas, w, h) =>
            {
                if (frame == 2)
                {
                    DrawLevelUpCrown(canvas, w, h, 12, 1);
                    DrawSparkleStar(canvas, w, h, 3, 8, 0xFFFFD700);
                    DrawSparkleStar(canvas, w, h, 21, 8, 0xFFFFD700);
                }
            });

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiRainbowGallopFrame(Bitmap skin, int frame)
    {
        int jumpDy = (frame % 2 == 1) ? -2 : 0;
        bool stepA = (frame == 0 || frame == 1);

        var runParts = new Dictionary<string, PartDef>(Q_STAND_PARTS, StringComparer.OrdinalIgnoreCase);

        // Четкий бег с подъемом ног вверх-вниз (без разрывов) и взмахом рук
        if (stepA)
        {
            runParts["rArmSide"] = new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 2, 15, 3, 10 }, 0, false, SIDE_SHADE, true, false);
            runParts["rArmFront"] = new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 5, 15, 4, 10 }, 0, false, 1.0f, false, false);
            runParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, 18, 3, 10 }, 0, false, 1.0f, false, false);

            runParts["rLegSide"] = new PartDef(new[] { 0, 20, 4, 12 }, new[] { 0, 36, 4, 12 }, new[] { 5, 25, 4, 6 }, 0, false, SIDE_SHADE, true, false);
            runParts["rLegFront"] = new PartDef(new[] { 4, 20, 4, 12 }, new[] { 4, 36, 4, 12 }, new[] { 9, 25, 5, 6 }, 0, false, 1.0f, false, false);
        }
        else
        {
            runParts["rArmSide"] = new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 2, 18, 3, 10 }, 0, false, SIDE_SHADE, true, false);
            runParts["rArmFront"] = new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 5, 18, 4, 10 }, 0, false, 1.0f, false, false);
            runParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, 15, 3, 10 }, 0, false, 1.0f, false, false);

            runParts["lLegSideHid"] = new PartDef(new[] { 16, 52, 4, 12 }, new[] { 0, 52, 4, 12 }, new[] { 10, 25, 4, 6 }, 0, false, SIDE_SHADE, true, false);
            runParts["lLegFront"] = new PartDef(new[] { 20, 52, 4, 12 }, new[] { 4, 52, 4, 12 }, new[] { 14, 25, 5, 6 }, 0, false, 1.0f, false, false);
        }

        using var bmp = RenderChibi34ToBitmap(
            skin,
            runParts,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y + jumpDy,
            blush: true,
            decorator: (canvas, w, h) =>
            {
                // Плавная горизонтальная радужная лента позади персонажа
                uint[] rainbow = { 0xFFFF1744, 0xFFFF9100, 0xFFFFEA00, 0xFF00E676, 0xFF00E5FF };
                int waveShift = (frame % 2 == 0) ? 0 : 1;
                for (int i = 0; i < rainbow.Length; i++)
                {
                    int y = 21 + i + waveShift;
                    for (int x = 0; x <= 4; x++)
                    {
                        uint col = rainbow[i];
                        // Плавное затухание хвоста слева
                        if (x == 0) col = (col & 0x00FFFFFF) | 0x66000000;
                        else if (x == 1) col = (col & 0x00FFFFFF) | 0xAA000000;
                        DrawPixel(canvas, w, h, x, y, col);
                    }
                }
            });

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiNodFrame(Bitmap skin, int frame)
    {
        int nodY = (frame == 1) ? 2 : (frame == 3) ? 1 : 0;
        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_STAND_PARTS,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_STAND_Y,
            headDy: nodY);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiSulkFrame(Bitmap skin, int frame)
    {
        int headX = (frame == 1) ? -1 : 0;
        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_STAND_PARTS,
            STAND_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X + headX,
            drawY: DESKTOP_STAND_Y,
            headDy: (frame == 1) ? 1 : 0,
            blush: true);

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiEatFrame(Bitmap skin, int frame)
    {
        int treatY = (frame == 1 || frame == 2) ? 16 : 20;
        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_SIT_PARTS,
            SIT_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_SIT_Y,
            headDy: (frame == 2) ? 1 : 0,
            blush: frame >= 2,
            decorator: (canvas, w, h) =>
            {
                // Лакомство в ручках
                DrawPixel(canvas, w, h, 14, treatY, 0xFFFF80AB);
                DrawPixel(canvas, w, h, 15, treatY, 0xFFFF4081);
                DrawPixel(canvas, w, h, 14, treatY + 1, 0xFFFF4081);
            });

        return ToBitmapSource(bmp);
    }

    public static BitmapSource RenderChibiLoveFrame(Bitmap skin, int frame)
    {
        int breath = (frame == 1) ? 1 : 0;
        using var bmp = RenderChibi34ToBitmap(
            skin,
            Q_SIT_PARTS,
            SIT_ORDER,
            DESKTOP_CELL_W,
            DESKTOP_CELL_H,
            drawX: DESKTOP_X,
            drawY: DESKTOP_SIT_Y + breath,
            headDy: 0,
            bodyDy: 0,
            blush: true,
            decorator: (canvas, w, h) =>
            {
                if (frame == 0)
                {
                    DrawHeart(canvas, w, h, 3, 7, 0xFFFF4081);
                    DrawHeart(canvas, w, h, 21, 11, 0xFFFF80AB);
                }
                else
                {
                    DrawHeart(canvas, w, h, 3, 4, 0xFFFF1744);
                    DrawHeart(canvas, w, h, 21, 7, 0xFFFF4081);
                    DrawSparkleStar(canvas, w, h, 12, 0, 0xFFFF80AB);
                }
            });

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
        var dragParts = new Dictionary<string, PartDef>(Q_STAND_PARTS, StringComparer.OrdinalIgnoreCase);
        int rLegKick = (frame == 1) ? -1 : 0;
        int lLegKick = (frame == 0) ? -1 : 0;

        dragParts["rArmSide"] = new PartDef(new[] { 40, 20, 4, 12 }, new[] { 40, 36, 4, 12 }, new[] { 2, 13, 3, 10 }, 0, false, SIDE_SHADE, true, false);
        dragParts["rArmFront"] = new PartDef(new[] { 44, 20, 4, 12 }, new[] { 44, 36, 4, 12 }, new[] { 5, 13, 4, 10 }, 0, false, 1.0f, false, false);
        dragParts["lArmFront"] = new PartDef(new[] { 36, 52, 4, 12 }, new[] { 52, 52, 4, 12 }, new[] { 19, 13, 3, 10 }, 0, false, 1.0f, false, false);

        // Болтает ножками вверх-вниз (без разрыва по горизонтали)
        dragParts["rLegSide"] = new PartDef(new[] { 0, 20, 4, 12 }, new[] { 0, 36, 4, 12 }, new[] { 5, 27 + rLegKick, 4, 6 }, 0, false, SIDE_SHADE, true, false);
        dragParts["rLegFront"] = new PartDef(new[] { 4, 20, 4, 12 }, new[] { 4, 36, 4, 12 }, new[] { 9, 27 + rLegKick, 5, 6 }, 0, false, 1.0f, false, false);
        dragParts["lLegSideHid"] = new PartDef(new[] { 16, 52, 4, 12 }, new[] { 0, 52, 4, 12 }, new[] { 10, 27 + lLegKick, 4, 6 }, 0, false, SIDE_SHADE, true, false);
        dragParts["lLegFront"] = new PartDef(new[] { 20, 52, 4, 12 }, new[] { 4, 52, 4, 12 }, new[] { 14, 27 + lLegKick, 5, 6 }, 0, false, 1.0f, false, false);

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
