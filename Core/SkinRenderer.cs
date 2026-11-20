using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace Loli_doll.Core;

public static class SkinRenderer
{
    public static BitmapSource? RenderChibiPreview(Bitmap skin)
    {
        if (skin == null) return null;

        try
        {
            // 72 x 96 пикселей для чиби-персонажа
            using var bmp = new Bitmap(72, 96, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);

            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.SmoothingMode = SmoothingMode.None;

            void DrawPart(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
            {
                var src = new Rectangle(sx, sy, sw, sh);
                var dst = new Rectangle(dx, dy, dw, dh);
                g.DrawImage(skin, dst, src, GraphicsUnit.Pixel);
            }

            // Ноги (Y: 68, H: 22)
            // Правая нога
            DrawPart(4, 20, 4, 12, 24, 68, 10, 22);
            DrawPart(4, 36, 4, 12, 24, 68, 10, 22);
            // Левая нога
            DrawPart(20, 52, 4, 12, 36, 68, 10, 22);
            DrawPart(4, 52, 4, 12, 36, 68, 10, 22);

            // Туловище (Y: 46, H: 24, W: 22)
            DrawPart(20, 20, 8, 12, 24, 46, 22, 24);
            DrawPart(20, 36, 8, 12, 24, 46, 22, 24);

            // Руки
            // Правая рука
            DrawPart(44, 20, 4, 12, 14, 47, 10, 21);
            DrawPart(44, 36, 4, 12, 14, 47, 10, 21);
            // Левая рука
            DrawPart(36, 52, 4, 12, 46, 47, 10, 21);
            DrawPart(52, 52, 4, 12, 46, 47, 10, 21);

            // Голова (Чиби-голова крупная: 44x44, оверлей волос: 48x48)
            DrawPart(8, 8, 8, 8, 13, 6, 44, 44);
            DrawPart(40, 8, 8, 8, 11, 4, 48, 48);

            // Масштабируем до четких 144x192
            using var finalBmp = new Bitmap(144, 192, PixelFormat.Format32bppArgb);
            using var fg = Graphics.FromImage(finalBmp);
            fg.InterpolationMode = InterpolationMode.NearestNeighbor;
            fg.PixelOffsetMode = PixelOffsetMode.Half;
            fg.DrawImage(bmp, 0, 0, 144, 192);

            return ToBitmapSource(finalBmp);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка рендера чиби-скина: {ex.Message}");
            return null;
        }
    }

    public static BitmapSource? RenderFacePreview(Bitmap skin)
    {
        if (skin == null) return null;

        try
        {
            // Лицо + прическа 64x64
            using var bmp = new Bitmap(64, 64, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);

            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            // База лица
            g.DrawImage(skin, new Rectangle(0, 0, 64, 64), new Rectangle(8, 8, 8, 8), GraphicsUnit.Pixel);
            // Оверлей волос/шляпы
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
            // Классический вид Minecraft 16x32, отмасштабированный в 128x256
            using var bmp = new Bitmap(16, 32, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);

            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            void DrawPart(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
            {
                var src = new Rectangle(sx, sy, sw, sh);
                var dst = new Rectangle(dx, dy, dw, dh);
                g.DrawImage(skin, dst, src, GraphicsUnit.Pixel);
            }

            // Ноги
            DrawPart(4, 20, 4, 12, 4, 20, 4, 12);
            DrawPart(4, 36, 4, 12, 4, 20, 4, 12);
            DrawPart(20, 52, 4, 12, 8, 20, 4, 12);
            DrawPart(4, 52, 4, 12, 8, 20, 4, 12);

            // Тело
            DrawPart(20, 20, 8, 12, 4, 8, 8, 12);
            DrawPart(20, 36, 8, 12, 4, 8, 8, 12);

            // Руки
            DrawPart(44, 20, 4, 12, 0, 8, 4, 12);
            DrawPart(44, 36, 4, 12, 0, 8, 4, 12);
            DrawPart(36, 52, 4, 12, 12, 8, 4, 12);
            DrawPart(52, 52, 4, 12, 12, 8, 4, 12);

            // Голова
            DrawPart(8, 8, 8, 8, 4, 0, 8, 8);
            DrawPart(40, 8, 8, 8, 4, 0, 8, 8);

            // Масштабируем до 128x256
            using var finalBmp = new Bitmap(128, 256, PixelFormat.Format32bppArgb);
            using var fg = Graphics.FromImage(finalBmp);
            fg.InterpolationMode = InterpolationMode.NearestNeighbor;
            fg.PixelOffsetMode = PixelOffsetMode.Half;
            fg.DrawImage(bmp, 0, 0, 128, 256);

            return ToBitmapSource(finalBmp);
        }
        catch
        {
            return null;
        }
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
}
