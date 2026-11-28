using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media.Imaging;

namespace Loli_doll.Core;

public class AnimationClip
{
    public string Name { get; set; } = "";
    public int Row { get; set; }
    public int FrameCount { get; set; }
    public int[] DelaysMs { get; set; } = Array.Empty<int>();
    public BitmapSource[] Frames { get; set; } = Array.Empty<BitmapSource>();
}

public class SpriteSheetManager
{
    private static SpriteSheetManager? _instance;
    public static SpriteSheetManager Instance => _instance ??= new SpriteSheetManager();

    private readonly Dictionary<string, AnimationClip> _clips = new(StringComparer.OrdinalIgnoreCase);
    private SkinItem? _activeSkin;
    private Dictionary<string, AnimationClip> _customClips = new(StringComparer.OrdinalIgnoreCase);
    private bool _use34View = true;

    public int CellWidth { get; private set; } = 65;
    public int CellHeight { get; private set; } = 54; // Обрезаем снизу лишнюю пустоту до уровня пола
    public int RawCellHeight { get; private set; } = 74;

    private bool _isLoaded = false;

    public SkinItem? ActiveSkin => _activeSkin;

    public bool Use34View
    {
        get => _use34View;
        set
        {
            if (_use34View != value)
            {
                _use34View = value;
                SetActiveSkin(_activeSkin);
            }
        }
    }

    public void SetActiveSkin(SkinItem? skin)
    {
        _activeSkin = skin;
        _customClips.Clear();

        if (_use34View)
        {
            try
            {
                string skinPath = skin?.FilePath ?? "";
                if (string.IsNullOrEmpty(skinPath) || !File.Exists(skinPath))
                {
                    skinPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "skins", "loli_default.png");
                    if (!File.Exists(skinPath))
                        skinPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "skin.png");
                }

                if (File.Exists(skinPath))
                {
                    using var bmp = new System.Drawing.Bitmap(skinPath);
                    _customClips = SkinRenderer.GenerateSkinAnimationClips(bmp);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка генерации 3/4 клипов: {ex.Message}");
            }
        }
        else if (skin != null && !skin.Id.Equals("loli_default", StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                if (File.Exists(skin.FilePath))
                {
                    using var bmp = new System.Drawing.Bitmap(skin.FilePath);
                    _customClips = SkinRenderer.GenerateSkinAnimationClips(bmp);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка генерации клипов скина: {ex.Message}");
            }
        }
    }

    public void Load()
    {
        if (_isLoaded) return;

        try
        {
            // Загружаем мастер-спрайтшит
            var sheetUri = new Uri("pack://application:,,,/Assets/chibi-616eb6c43e1bcdd2-spritesheet.png");
            var streamInfo = System.Windows.Application.GetResourceStream(sheetUri);
            if (streamInfo == null)
            {
                // Попробуем с диска если в ресурсах пока нет
                string diskPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "chibi-616eb6c43e1bcdd2-spritesheet.png");
                if (File.Exists(diskPath))
                {
                    sheetUri = new Uri(diskPath, UriKind.Absolute);
                }
            }

            var masterBitmap = new BitmapImage();
            masterBitmap.BeginInit();
            if (streamInfo != null)
                masterBitmap.StreamSource = streamInfo.Stream;
            else
                masterBitmap.UriSource = sheetUri;
            masterBitmap.CacheOption = BitmapCacheOption.OnLoad;
            masterBitmap.EndInit();
            masterBitmap.Freeze();

            // Читаем JSON манифест
            string jsonText = "";
            var jsonUri = new Uri("pack://application:,,,/Assets/chibi-616eb6c43e1bcdd2-spritesheet.json");
            var jsonStreamInfo = System.Windows.Application.GetResourceStream(jsonUri);
            if (jsonStreamInfo != null)
            {
                using var reader = new StreamReader(jsonStreamInfo.Stream);
                jsonText = reader.ReadToEnd();
            }
            else
            {
                string jsonDisk = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "chibi-616eb6c43e1bcdd2-spritesheet.json");
                if (File.Exists(jsonDisk))
                    jsonText = File.ReadAllText(jsonDisk);
            }

            if (!string.IsNullOrEmpty(jsonText))
            {
                using var doc = JsonDocument.Parse(jsonText);
                var root = doc.RootElement;

                if (root.TryGetProperty("cell", out var cellProp))
                {
                    CellWidth = cellProp.GetProperty("w").GetInt32();
                    RawCellHeight = cellProp.GetProperty("h").GetInt32();
                    // Высота персонажа до подошвы стоп = 54px (внутри 74px ячейки)
                    CellHeight = 54;
                }

                if (root.TryGetProperty("clips", out var clipsArray))
                {
                    foreach (var clipElem in clipsArray.EnumerateArray())
                    {
                        string name = clipElem.GetProperty("name").GetString() ?? "";
                        int row = clipElem.GetProperty("row").GetInt32();
                        int frames = clipElem.GetProperty("frames").GetInt32();

                        List<int> delays = new();
                        if (clipElem.TryGetProperty("delaysMs", out var delaysElem))
                        {
                            foreach (var d in delaysElem.EnumerateArray())
                            {
                                int ms = d.GetInt32();
                                delays.Add(ms > 0 ? ms : 200);
                            }
                        }

                        while (delays.Count < frames)
                            delays.Add(200);

                        var clip = new AnimationClip
                        {
                            Name = name,
                            Row = row,
                            FrameCount = frames,
                            DelaysMs = delays.ToArray(),
                            Frames = new BitmapSource[frames]
                        };

                        // Нарезаем кадры
                        for (int f = 0; f < frames; f++)
                        {
                            int x = f * CellWidth;
                            int y = row * RawCellHeight;

                            // Обрезаем до высоты 54 (чтобы ноги стояли на земле)
                            var cropped = new CroppedBitmap(masterBitmap, new Int32Rect(x, y, CellWidth, CellHeight));
                            cropped.Freeze();
                            clip.Frames[f] = cropped;
                        }

                        _clips[name] = clip;
                    }
                }
            }

            _isLoaded = true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка загрузки SpriteSheet: {ex.Message}");
        }
    }

    public AnimationClip? GetClip(string name)
    {
        if (!_isLoaded) Load();

        if (_customClips.TryGetValue(name, out var customClip))
            return customClip;

        if (_clips.TryGetValue(name, out var clip))
            return clip;

        if (_customClips.TryGetValue("sit", out var fallbackSit))
            return fallbackSit;

        if (_clips.TryGetValue("sit", out var fallbackClipSit))
            return fallbackClipSit;

        return null;
    }

    public bool HasClip(string name)
    {
        if (!_isLoaded) Load();
        return _customClips.ContainsKey(name) || _clips.ContainsKey(name);
    }
}
