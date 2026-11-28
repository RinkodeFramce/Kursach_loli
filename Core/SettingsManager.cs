using System;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace Loli_doll.Core;

public class AppSettings
{
    public double Scale { get; set; } = 1.0;
    public bool Topmost { get; set; } = true;
    public bool Use34View { get; set; } = true;
    public bool IsMirrored { get; set; } = false; // false = 3/4 (вправо), true = 4/3 (влево / отзеркалено)
    public bool MusicReaction { get; set; } = true;
    public bool TypingReaction { get; set; } = true;
    public bool AutoSleep { get; set; } = true;
    public bool RunAtStartup { get; set; } = false;
}

public class SettingsManager
{
    private static SettingsManager? _instance;
    public static SettingsManager Instance => _instance ??= new SettingsManager();

    private readonly string _settingsPath;
    public AppSettings Settings { get; private set; }

    public event Action? SettingsChanged;

    public SettingsManager()
    {
        _settingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.json");
        Settings = LoadSettings();
    }

    private AppSettings LoadSettings()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                string json = File.ReadAllText(_settingsPath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                if (loaded != null)
                {
                    loaded.Scale = Math.Clamp(loaded.Scale, 0.4, 2.5);
                    return loaded;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка загрузки настроек: {ex.Message}");
        }

        return new AppSettings();
    }

    public void SaveSettings()
    {
        try
        {
            string json = JsonSerializer.Serialize(Settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_settingsPath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка сохранения настроек: {ex.Message}");
        }

        SettingsChanged?.Invoke();
    }

    public void UpdateScale(double scale)
    {
        Settings.Scale = Math.Clamp(scale, 0.4, 2.5);
        SaveSettings();
    }

    public void UpdateTopmost(bool topmost)
    {
        Settings.Topmost = topmost;
        SaveSettings();
    }

    public void UpdateUse34View(bool use34)
    {
        Settings.Use34View = use34;
        SpriteSheetManager.Instance.Use34View = use34;
        SaveSettings();
    }

    public void UpdateIsMirrored(bool mirrored)
    {
        Settings.IsMirrored = mirrored;
        SaveSettings();
    }

    public void UpdateMusicReaction(bool enabled)
    {
        Settings.MusicReaction = enabled;
        AudioMonitor.Instance.IsEnabled = enabled;
        SaveSettings();
    }

    public void UpdateTypingReaction(bool enabled)
    {
        Settings.TypingReaction = enabled;
        TypingMonitor.Instance.IsEnabled = enabled;
        SaveSettings();
    }

    public void UpdateAutoSleep(bool enabled)
    {
        Settings.AutoSleep = enabled;
        SaveSettings();
    }

    public void UpdateRunAtStartup(bool runAtStartup)
    {
        Settings.RunAtStartup = runAtStartup;
        ApplyStartupRegistry(runAtStartup);
        SaveSettings();
    }

    private void ApplyStartupRegistry(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true);
            if (key != null)
            {
                string? exePath = Environment.ProcessPath;
                if (string.IsNullOrEmpty(exePath))
                    exePath = System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;

                if (enable && !string.IsNullOrEmpty(exePath))
                {
                    key.SetValue("Loli_doll", $"\"{exePath}\"");
                }
                else
                {
                    key.DeleteValue("Loli_doll", false);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка записи реестра автозапуска: {ex.Message}");
        }
    }
}
