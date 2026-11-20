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

    public static System.Collections.Generic.Dictionary<string, AnimationClip> GenerateSkinAnimationClips(Bitmap skin)
    {
        var dict = new System.Collections.Generic.Dictionary<string, AnimationClip>(StringComparer.OrdinalIgnoreCase);

        var sit0 = RenderChibiSittingFrame(skin, 0);
        var sit1 = RenderChibiSittingFrame(skin, 1);
        var stand0 = RenderChibiStandingFrame(skin, 0);
        var stand1 = RenderChibiStandingFrame(skin, 1);
        var joy0 = RenderChibiJoyFrame(skin, 0);
        var joy1 = RenderChibiJoyFrame(skin, 1);
        var wave0 = RenderChibiWaveFrame(skin, 0);
        var wave1 = RenderChibiWaveFrame(skin, 1);
        var swayLeft = RenderChibiSwayFrame(skin, -2);
        var swayRight = RenderChibiSwayFrame(skin, 2);
        var love0 = RenderChibiLoveFrame(skin, 0);
        var love1 = RenderChibiLoveFrame(skin, 1);
        var sleep0 = RenderChibiSleepFrame(skin, 0);
        var sleep1 = RenderChibiSleepFrame(skin, 1);
        var drag0 = RenderChibiDragFrame(skin, 0);
        var drag1 = RenderChibiDragFrame(skin, 1);

        // 1. sit (сидит на панели задач)
        dict["sit"] = new AnimationClip
        {
            Name = "sit",
            FrameCount = 2,
            DelaysMs = new[] { 600, 600 },
            Frames = new[] { sit0, sit1 }
        };

        // 2. idle & standtall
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
            FrameCount = 3,
            DelaysMs = new[] { 400, 500, 400 },
            Frames = new[] { sit0, stand0, sit0 }
        };

        // 3. joy, bounce, celebrate, cheer
        dict["joy"] = new AnimationClip
        {
            Name = "joy",
            FrameCount = 4,
            DelaysMs = new[] { 180, 260, 260, 180 },
            Frames = new[] { sit0, joy0, joy1, sit0 }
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

        // 5. happysway & dance (покачивание от радости / танец)
        dict["happysway"] = new AnimationClip
        {
            Name = "happysway",
            FrameCount = 4,
            DelaysMs = new[] { 320, 320, 320, 320 },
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

        // 8. nod & eat (кивок и кушание)
        dict["nod"] = new AnimationClip
        {
            Name = "nod",
            FrameCount = 3,
            DelaysMs = new[] { 250, 250, 250 },
            Frames = new[] { sit0, sit1, sit0 }
        };
        dict["eat"] = new AnimationClip
        {
            Name = "eat",
            FrameCount = 4,
            DelaysMs = new[] { 200, 200, 200, 200 },
            Frames = new[] { sit0, sit1, sit0, sit1 }
        };
        dict["clap"] = new AnimationClip
        {
            Name = "clap",
            FrameCount = 2,
            DelaysMs = new[] { 200, 200 },
            Frames = new[] { sit0, love0 }
        };

        // 9. sleep (сон)
        dict["sleep"] = new AnimationClip
        {
            Name = "sleep",
            FrameCount = 2,
            DelaysMs = new[] { 800, 800 },
            Frames = new[] { sleep0, sleep1 }
        };

        // 10. drag, jump, shiver (в воздухе / перетаскивание)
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

    public static BitmapSource RenderChibiSittingFrame(Bitmap skin, int frame)
    {
        using var cell = new Bitmap(65, 54, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(cell);
        SetupGraphics(g);

        void Draw(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
        {
            g.DrawImage(skin, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
        }

        int breathY = (frame == 1) ? -1 : 0;

        // Ноги (согнуты перед собой, покоятся на полу)
        Draw(4, 20, 4, 12, 25, 41, 7, 9);
        Draw(4, 36, 4, 12, 25, 41, 7, 9);
        Draw(20, 52, 4, 12, 33, 41, 7, 9);
        Draw(4, 52, 4, 12, 33, 41, 7, 9);

        // Туловище
        Draw(20, 20, 8, 12, 26, 31 + breathY, 13, 11);
        Draw(20, 36, 8, 12, 26, 31 + breathY, 13, 11);

        // Руки по бокам
        Draw(44, 20, 4, 12, 22, 32 + breathY, 4, 10);
        Draw(44, 36, 4, 12, 22, 32 + breathY, 4, 10);
        Draw(36, 52, 4, 12, 39, 32 + breathY, 4, 10);
        Draw(52, 52, 4, 12, 39, 32 + breathY, 4, 10);

        // Голова
        Draw(8, 8, 8, 8, 23, 15 + breathY, 19, 17);
        Draw(40, 8, 8, 8, 22, 14 + breathY, 21, 19);

        return ToBitmapSource(cell);
    }

    public static BitmapSource RenderChibiStandingFrame(Bitmap skin, int frame)
    {
        using var cell = new Bitmap(65, 54, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(cell);
        SetupGraphics(g);

        void Draw(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
        {
            g.DrawImage(skin, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
        }

        int breathY = (frame == 1) ? -1 : 0;

        // Ноги (стоят прямо на полу y=49)
        Draw(4, 20, 4, 12, 27, 37, 5, 12);
        Draw(4, 36, 4, 12, 27, 37, 5, 12);
        Draw(20, 52, 4, 12, 33, 37, 5, 12);
        Draw(4, 52, 4, 12, 33, 37, 5, 12);

        // Туловище
        Draw(20, 20, 8, 12, 26, 26 + breathY, 13, 12);
        Draw(20, 36, 8, 12, 26, 26 + breathY, 13, 12);

        // Руки
        Draw(44, 20, 4, 12, 22, 27 + breathY, 4, 11);
        Draw(44, 36, 4, 12, 22, 27 + breathY, 4, 11);
        Draw(36, 52, 4, 12, 39, 27 + breathY, 4, 11);
        Draw(52, 52, 4, 12, 39, 27 + breathY, 4, 11);

        // Голова
        Draw(8, 8, 8, 8, 23, 10 + breathY, 19, 17);
        Draw(40, 8, 8, 8, 22, 9 + breathY, 21, 19);

        return ToBitmapSource(cell);
    }

    public static BitmapSource RenderChibiJoyFrame(Bitmap skin, int frame)
    {
        using var cell = new Bitmap(65, 54, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(cell);
        SetupGraphics(g);

        void Draw(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
        {
            g.DrawImage(skin, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
        }

        int jumpY = (frame == 1) ? -2 : 0;

        // Ножки в воздухе
        Draw(4, 20, 4, 12, 27, 34 + jumpY, 5, 10);
        Draw(4, 36, 4, 12, 27, 34 + jumpY, 5, 10);
        Draw(20, 52, 4, 12, 33, 34 + jumpY, 5, 10);
        Draw(4, 52, 4, 12, 33, 34 + jumpY, 5, 10);

        // Туловище
        Draw(20, 20, 8, 12, 26, 23 + jumpY, 13, 12);
        Draw(20, 36, 8, 12, 26, 23 + jumpY, 13, 12);

        // Руки подняты вверх в восторге!
        Draw(44, 20, 4, 12, 20, 16 + jumpY, 5, 11);
        Draw(44, 36, 4, 12, 20, 16 + jumpY, 5, 11);
        Draw(36, 52, 4, 12, 40, 16 + jumpY, 5, 11);
        Draw(52, 52, 4, 12, 40, 16 + jumpY, 5, 11);

        // Голова
        Draw(8, 8, 8, 8, 23, 7 + jumpY, 19, 17);
        Draw(40, 8, 8, 8, 22, 6 + jumpY, 21, 19);

        // Розовый румянец от счастья
        using var blushBrush = new SolidBrush(System.Drawing.Color.FromArgb(140, 255, 105, 180));
        g.FillRectangle(blushBrush, 24, 19 + jumpY, 3, 2);
        g.FillRectangle(blushBrush, 38, 19 + jumpY, 3, 2);

        return ToBitmapSource(cell);
    }

    public static BitmapSource RenderChibiWaveFrame(Bitmap skin, int frame)
    {
        using var cell = new Bitmap(65, 54, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(cell);
        SetupGraphics(g);

        void Draw(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
        {
            g.DrawImage(skin, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
        }

        // Ноги сидят
        Draw(4, 20, 4, 12, 25, 41, 7, 9);
        Draw(4, 36, 4, 12, 25, 41, 7, 9);
        Draw(20, 52, 4, 12, 33, 41, 7, 9);
        Draw(4, 52, 4, 12, 33, 41, 7, 9);

        // Туловище
        Draw(20, 20, 8, 12, 26, 31, 13, 11);
        Draw(20, 36, 8, 12, 26, 31, 13, 11);

        // Левая рука лежит спокойно
        Draw(36, 52, 4, 12, 39, 32, 4, 10);
        Draw(52, 52, 4, 12, 39, 32, 4, 10);

        // Правая рука машет!
        if (frame == 0)
        {
            Draw(44, 20, 4, 12, 20, 20, 5, 11);
            Draw(44, 36, 4, 12, 20, 20, 5, 11);
        }
        else
        {
            Draw(44, 20, 4, 12, 18, 16, 6, 11);
            Draw(44, 36, 4, 12, 18, 16, 6, 11);
        }

        // Голова
        Draw(8, 8, 8, 8, 23, 15, 19, 17);
        Draw(40, 8, 8, 8, 22, 14, 21, 19);

        return ToBitmapSource(cell);
    }

    public static BitmapSource RenderChibiSwayFrame(Bitmap skin, int offsetX)
    {
        using var cell = new Bitmap(65, 54, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(cell);
        SetupGraphics(g);

        void Draw(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
        {
            g.DrawImage(skin, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
        }

        // Ноги сидят с небольшим смещением
        Draw(4, 20, 4, 12, 25 + (offsetX / 2), 41, 7, 9);
        Draw(4, 36, 4, 12, 25 + (offsetX / 2), 41, 7, 9);
        Draw(20, 52, 4, 12, 33 + (offsetX / 2), 41, 7, 9);
        Draw(4, 52, 4, 12, 33 + (offsetX / 2), 41, 7, 9);

        // Туловище
        Draw(20, 20, 8, 12, 26 + offsetX, 31, 13, 11);
        Draw(20, 36, 8, 12, 26 + offsetX, 31, 13, 11);

        // Руки
        Draw(44, 20, 4, 12, 22 + offsetX, 32, 4, 10);
        Draw(44, 36, 4, 12, 22 + offsetX, 32, 4, 10);
        Draw(36, 52, 4, 12, 39 + offsetX, 32, 4, 10);
        Draw(52, 52, 4, 12, 39 + offsetX, 32, 4, 10);

        // Голова чуть наклонена в сторону покачивания
        Draw(8, 8, 8, 8, 23 + offsetX, 14, 19, 17);
        Draw(40, 8, 8, 8, 22 + offsetX, 13, 21, 19);

        return ToBitmapSource(cell);
    }

    public static BitmapSource RenderChibiLoveFrame(Bitmap skin, int frame)
    {
        using var cell = new Bitmap(65, 54, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(cell);
        SetupGraphics(g);

        void Draw(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
        {
            g.DrawImage(skin, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
        }

        // Ножки
        Draw(4, 20, 4, 12, 25, 41, 7, 9);
        Draw(4, 36, 4, 12, 25, 41, 7, 9);
        Draw(20, 52, 4, 12, 33, 41, 7, 9);
        Draw(4, 52, 4, 12, 33, 41, 7, 9);

        // Туловище
        Draw(20, 20, 8, 12, 26, 31, 13, 11);
        Draw(20, 36, 8, 12, 26, 31, 13, 11);

        // Ручки прижаты к груди от счастья
        Draw(44, 20, 4, 12, 27, 33, 5, 8);
        Draw(44, 36, 4, 12, 27, 33, 5, 8);
        Draw(36, 52, 4, 12, 33, 33, 5, 8);
        Draw(52, 52, 4, 12, 33, 33, 5, 8);

        // Голова
        Draw(8, 8, 8, 8, 23, 15, 19, 17);
        Draw(40, 8, 8, 8, 22, 14, 21, 19);

        // Милый румянец на щечках
        using var blush = new SolidBrush(System.Drawing.Color.FromArgb(170, 255, 90, 160));
        g.FillRectangle(blush, 24, 26, 3, 2);
        g.FillRectangle(blush, 38, 26, 3, 2);

        return ToBitmapSource(cell);
    }

    public static BitmapSource RenderChibiSleepFrame(Bitmap skin, int frame)
    {
        using var cell = new Bitmap(65, 54, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(cell);
        SetupGraphics(g);

        void Draw(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
        {
            g.DrawImage(skin, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
        }

        int breathY = (frame == 1) ? 1 : 0;

        // Ножки
        Draw(4, 20, 4, 12, 25, 42 + breathY, 7, 9);
        Draw(4, 36, 4, 12, 25, 42 + breathY, 7, 9);
        Draw(20, 52, 4, 12, 33, 42 + breathY, 7, 9);
        Draw(4, 52, 4, 12, 33, 42 + breathY, 7, 9);

        // Туловище чуть приспущено
        Draw(20, 20, 8, 12, 26, 32 + breathY, 13, 11);
        Draw(20, 36, 8, 12, 26, 32 + breathY, 13, 11);

        // Ручки мирно сложены
        Draw(44, 20, 4, 12, 25, 34 + breathY, 5, 9);
        Draw(44, 36, 4, 12, 25, 34 + breathY, 5, 9);
        Draw(36, 52, 4, 12, 35, 34 + breathY, 5, 9);
        Draw(52, 52, 4, 12, 35, 34 + breathY, 5, 9);

        // Голова
        Draw(8, 8, 8, 8, 23, 16 + breathY, 19, 17);
        Draw(40, 8, 8, 8, 22, 15 + breathY, 21, 19);

        // Закрытые глазки
        using var eyePen = new Pen(System.Drawing.Color.FromArgb(200, 70, 50, 60), 1.5f);
        g.DrawLine(eyePen, 26, 25 + breathY, 30, 25 + breathY);
        g.DrawLine(eyePen, 35, 25 + breathY, 39, 25 + breathY);

        return ToBitmapSource(cell);
    }

    public static BitmapSource RenderChibiDragFrame(Bitmap skin, int frame)
    {
        using var cell = new Bitmap(65, 54, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(cell);
        SetupGraphics(g);

        void Draw(int sx, int sy, int sw, int sh, int dx, int dy, int dw, int dh)
        {
            g.DrawImage(skin, new Rectangle(dx, dy, dw, dh), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
        }

        int swingX = (frame == 1) ? 1 : -1;

        // Ноги болтаются в воздухе
        Draw(4, 20, 4, 12, 26 + swingX, 33, 5, 12);
        Draw(4, 36, 4, 12, 26 + swingX, 33, 5, 12);
        Draw(20, 52, 4, 12, 34 - swingX, 33, 5, 12);
        Draw(4, 52, 4, 12, 34 - swingX, 33, 5, 12);

        // Туловище свисает
        Draw(20, 20, 8, 12, 26, 22, 13, 12);
        Draw(20, 36, 8, 12, 26, 22, 13, 12);

        // Руки раскинуты в стороны
        Draw(44, 20, 4, 12, 18, 24, 6, 10);
        Draw(44, 36, 4, 12, 18, 24, 6, 10);
        Draw(36, 52, 4, 12, 41, 24, 6, 10);
        Draw(52, 52, 4, 12, 41, 24, 6, 10);

        // Голова
        Draw(8, 8, 8, 8, 23, 7, 19, 17);
        Draw(40, 8, 8, 8, 22, 6, 21, 19);

        return ToBitmapSource(cell);
    }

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
}
