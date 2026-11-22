using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Loli_doll.Core;

public class SkinCatalogManager
{
    private static SkinCatalogManager? _instance;
    public static SkinCatalogManager Instance => _instance ??= new SkinCatalogManager();

    private readonly string _skinsDir;
    private readonly string _catalogJsonPath;
    private readonly string _activeSkinPath;

    public ObservableCollection<SkinItem> Skins { get; } = new();

    private SkinItem? _activeSkin;
    public SkinItem? ActiveSkin
    {
        get => _activeSkin;
        private set
        {
            _activeSkin = value;
            foreach (var s in Skins)
            {
                s.IsActive = (s == value);
            }
        }
    }

    public event Action<SkinItem>? SkinApplied;

    public SkinCatalogManager()
    {
        _skinsDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "skins");
        Directory.CreateDirectory(_skinsDir);

        _catalogJsonPath = Path.Combine(_skinsDir, "catalog.json");
        _activeSkinPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "active_skin.json");

        EnsureDefaultSkinsExtracted();
        LoadCatalog();
    }

    private void EnsureDefaultSkinsExtracted()
    {
        try
        {
            Directory.CreateDirectory(_skinsDir);

            // Если catalog.json нет на диске - извлекаем из встроенных ресурсов приложения
            if (!File.Exists(_catalogJsonPath))
            {
                var uri = new Uri("pack://application:,,,/Assets/skins/catalog.json");
                var streamInfo = System.Windows.Application.GetResourceStream(uri);
                if (streamInfo != null)
                {
                    using var fs = File.Create(_catalogJsonPath);
                    streamInfo.Stream.CopyTo(fs);
                }
            }

            // Извлекаем все встроенные скины если их нет на диске
            string[] defaultSkins = {
                "loli_default.png", "miku.png", "rem.png", "anya.png", "nezuko.png", "hutao.png",
                "chika.png", "zerotwo.png", "maid_pink.png", "neko_chan.png", "bunny_pastel.png",
                "sakura_kimono.png", "strawberry_milk.png", "gothic_lolita.png", "alex.png", "steve.png",
                "dream.png", "ender_girl.png", "creeper_girl.png", "diamond_knight.png", "panda_kigurumi.png",
                "winter_cozy.png", "sleepy_cloud.png", "froggy_onesie.png", "angel_light.png",
                "demon_succubus.png", "kitsune_fox.png", "forest_elf.png", "ice_princess.png", "cyber_neon.png"
            };

            foreach (var s in defaultSkins)
            {
                string targetPath = Path.Combine(_skinsDir, s);
                if (!File.Exists(targetPath))
                {
                    try
                    {
                        var uri = new Uri($"pack://application:,,,/Assets/skins/{s}");
                        var streamInfo = System.Windows.Application.GetResourceStream(uri);
                        if (streamInfo != null)
                        {
                            using var fs = File.Create(targetPath);
                            streamInfo.Stream.CopyTo(fs);
                        }
                    }
                    catch { }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка извлечения встроенных скинов: {ex.Message}");
        }
    }

    public void LoadCatalog()
    {
        Skins.Clear();

        var loadedList = new List<SkinItem>();

        // 1. Читаем из catalog.json
        if (File.Exists(_catalogJsonPath))
        {
            try
            {
                string json = File.ReadAllText(_catalogJsonPath);
                var items = JsonSerializer.Deserialize<List<SkinJsonDto>>(json);
                if (items != null)
                {
                    foreach (var dto in items)
                    {
                        string skinFile = Path.Combine(_skinsDir, dto.fileName);
                        if (File.Exists(skinFile))
                        {
                            var item = new SkinItem
                            {
                                Id = dto.id,
                                Name = dto.name,
                                Category = dto.category,
                                Description = dto.description,
                                FileName = dto.fileName,
                                FilePath = skinFile,
                                Tags = dto.tags ?? new List<string>(),
                                IsFavorite = dto.isFavorite
                            };
                            loadedList.Add(item);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка чтения catalog.json: {ex.Message}");
            }
        }

        // 2. Сканируем папку на случай пользовательских скинов, которых еще нет в catalog.json
        try
        {
            var existingFiles = Directory.GetFiles(_skinsDir, "*.png");
            foreach (var file in existingFiles)
            {
                string fn = Path.GetFileName(file);
                if (!loadedList.Any(s => s.FileName.Equals(fn, StringComparison.OrdinalIgnoreCase)))
                {
                    string baseName = Path.GetFileNameWithoutExtension(file);
                    var customItem = new SkinItem
                    {
                        Id = "custom_" + Guid.NewGuid().ToString("N")[..8],
                        Name = baseName,
                        Category = "Мои скины",
                        Description = $"Пользовательский скин ({fn})",
                        FileName = fn,
                        FilePath = file,
                        Tags = new List<string> { "пользовательский", "custom", baseName.ToLowerInvariant() },
                        IsFavorite = false
                    };
                    loadedList.Add(customItem);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка сканирования скинов: {ex.Message}");
        }

        // 3. Генерируем превью
        foreach (var skin in loadedList)
        {
            GeneratePreviews(skin);
            Skins.Add(skin);
        }

        // 4. Восстанавливаем активный скин
        RestoreActiveSkin();
    }

    private void GeneratePreviews(SkinItem skin)
    {
        try
        {
            if (File.Exists(skin.FilePath))
            {
                using var bmp = new Bitmap(skin.FilePath);
                skin.ChibiPreview = SkinRenderer.RenderChibiPreview(bmp);
                skin.FrontPreview = SkinRenderer.RenderChibiFrontPreview(bmp);
                skin.FacePreview = SkinRenderer.RenderFacePreview(bmp);
                skin.ClassicPreview = SkinRenderer.RenderClassicPreview(bmp);
                skin.RawTexture = SkinRenderer.ToBitmapSource(bmp);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка генерации превью для {skin.Name}: {ex.Message}");
        }
    }

    public void ApplySkin(SkinItem skin)
    {
        if (skin == null) return;

        ActiveSkin = skin;
        SaveActiveSkin(skin);
        SkinApplied?.Invoke(skin);
    }

    public async Task<SkinItem?> DownloadSkinByNicknameAsync(string nickname)
    {
        if (string.IsNullOrWhiteSpace(nickname)) return null;

        nickname = nickname.Trim();
        string fileName = $"mc_{nickname.ToLowerInvariant()}.png";
        string filePath = Path.Combine(_skinsDir, fileName);

        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            string url = $"https://minotar.net/skin/{nickname}";
            byte[] bytes = await client.GetByteArrayAsync(url);

            if (bytes.Length > 500)
            {
                await File.WriteAllBytesAsync(filePath, bytes);

                var existing = Skins.FirstOrDefault(s => s.FileName.Equals(fileName, StringComparison.OrdinalIgnoreCase));
                if (existing != null)
                {
                    GeneratePreviews(existing);
                    return existing;
                }

                var newItem = new SkinItem
                {
                    Id = "mc_" + nickname.ToLowerInvariant(),
                    Name = $"Игрок: {nickname}",
                    Category = "Мои скины",
                    Description = $"Официальный скин игрока Minecraft: {nickname}",
                    FileName = fileName,
                    FilePath = filePath,
                    Tags = new List<string> { "minecraft", "игрок", nickname.ToLowerInvariant() },
                    IsFavorite = true
                };

                GeneratePreviews(newItem);
                Skins.Insert(0, newItem);
                SaveCatalogJson();
                return newItem;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка скачивания скина {nickname}: {ex.Message}");
        }

        return null;
    }

    public SkinItem? ImportSkinFile(string sourceFilePath, string? customName = null)
    {
        if (!File.Exists(sourceFilePath)) return null;

        try
        {
            string origName = Path.GetFileName(sourceFilePath);
            string destFileName = $"custom_{Guid.NewGuid().ToString("N")[..6]}_{origName}";
            string destPath = Path.Combine(_skinsDir, destFileName);

            File.Copy(sourceFilePath, destPath, true);

            string title = string.IsNullOrWhiteSpace(customName)
                ? Path.GetFileNameWithoutExtension(sourceFilePath)
                : customName;

            var newItem = new SkinItem
            {
                Id = "custom_" + Guid.NewGuid().ToString("N")[..8],
                Name = title,
                Category = "Мои скины",
                Description = $"Импортированный скин ({origName})",
                FileName = destFileName,
                FilePath = destPath,
                Tags = new List<string> { "импорт", "пользовательский", title.ToLowerInvariant() },
                IsFavorite = true
            };

            GeneratePreviews(newItem);
            Skins.Insert(0, newItem);
            SaveCatalogJson();
            return newItem;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка импорта скина: {ex.Message}");
            return null;
        }
    }

    public void SaveCatalogJson()
    {
        try
        {
            var dtos = Skins.Select(s => new SkinJsonDto
            {
                id = s.Id,
                name = s.Name,
                category = s.Category,
                description = s.Description,
                fileName = s.FileName,
                tags = s.Tags,
                isFavorite = s.IsFavorite
            }).ToList();

            string json = JsonSerializer.Serialize(dtos, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_catalogJsonPath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка сохранения catalog.json: {ex.Message}");
        }
    }

    private void SaveActiveSkin(SkinItem skin)
    {
        try
        {
            File.WriteAllText(_activeSkinPath, JsonSerializer.Serialize(new { skinId = skin.Id, fileName = skin.FileName }));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка сохранения active_skin: {ex.Message}");
        }
    }

    private void RestoreActiveSkin()
    {
        try
        {
            if (File.Exists(_activeSkinPath))
            {
                string json = File.ReadAllText(_activeSkinPath);
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("skinId", out var idProp))
                {
                    string id = idProp.GetString() ?? "";
                    var match = Skins.FirstOrDefault(s => s.Id == id);
                    if (match != null)
                    {
                        ActiveSkin = match;
                        return;
                    }
                }
            }
        }
        catch { }

        // По умолчанию активен loli_default
        ActiveSkin = Skins.FirstOrDefault(s => s.Id == "loli_default") ?? Skins.FirstOrDefault();
    }

    private class SkinJsonDto
    {
        public string id { get; set; } = "";
        public string name { get; set; } = "";
        public string category { get; set; } = "";
        public string description { get; set; } = "";
        public string fileName { get; set; } = "";
        public List<string>? tags { get; set; }
        public bool isFavorite { get; set; }
    }
}
