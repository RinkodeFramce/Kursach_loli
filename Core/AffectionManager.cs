using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Loli_doll.Core;

public class AffectionManager
{
    private static AffectionManager? _instance;
    public static AffectionManager Instance => _instance ??= new AffectionManager();

    private readonly string _saveFilePath;

    public double Happiness { get; private set; } = 75.0; // 0..100%
    public int Experience { get; private set; } = 0;
    public int Level { get; private set; } = 1;

    private double _activeTimeAccumulator = 0.0;

    public event Action? StatsChanged;
    public event Action<int>? LevelUp;

    // Справочник анимаций по уровням
    public static readonly Dictionary<string, (string DisplayName, int RequiredLevel)> AnimationTiers = new(StringComparer.OrdinalIgnoreCase)
    {
        // Уровень 1 (Базовые - доступны сразу)
        { "standtall", ("Потянуться (Stand Tall)", 1) },
        { "wave", ("Помахать ручкой (Wave)", 1) },
        { "sulk", ("Засмущаться (Sulk)", 1) },
        { "nod", ("Кивнуть (Nod)", 1) },
        { "eat", ("Кушать (Eat)", 1) },
        { "love", ("Любовь / Сердечки (Love)", 1) },

        // Уровень 2 (Приятель)
        { "joy", ("Порадоваться (Joy)", 2) },
        { "bounce", ("Подпрыгнуть (Bounce)", 2) },
        { "spin", ("Покружиться (Spin)", 2) },

        // Уровень 3 (Хороший друг)
        { "dance", ("Танец (Dance)", 3) },
        { "clap", ("Аплодисменты (Clap)", 3) },
        { "spotlight", ("В центре внимания (Spotlight)", 3) },
        { "bow", ("Поклон (Bow)", 3) },

        // Уровень 4 (Лучший друг)
        { "cheer", ("Поддержка / Флажок (Cheer)", 4) },
        { "celebrate", ("Праздник (Celebrate)", 4) },
        { "piglindance", ("Танец пиглина (Piglin Dance)", 4) },
        { "drinkpotion", ("Выпить зелье (Drink Potion)", 4) },

        // Уровень 5 (Родная душа)
        { "totem", ("Тотем бессмертия (Totem)", 5) },
        { "goldenapple", ("Золотое яблоко (Golden Apple)", 5) },
        { "levelup", ("Триумф (Level Up)", 5) },
        { "rainbowgallop", ("Радужный бег (Rainbow)", 5) },
    };

    public static string GetAnimationDisplayName(string clipName)
    {
        if (AnimationTiers.TryGetValue(clipName, out var info))
            return info.DisplayName;
        return clipName;
    }

    public static int GetRequiredLevel(string clipName)
    {
        if (AnimationTiers.TryGetValue(clipName, out var info))
            return info.RequiredLevel;
        return 1;
    }

    public bool IsAnimationUnlocked(string clipName)
    {
        int req = GetRequiredLevel(clipName);
        return Level >= req;
    }

    public int ExpForNextLevel => Level switch
    {
        1 => 150,  // Переход на 2 уровень
        2 => 350,  // Переход на 3 уровень
        3 => 700,  // Переход на 4 уровень
        4 => 1200, // Переход на 5 уровень
        _ => 0     // Максимальный уровень
    };

    public string FriendshipTitle => Level switch
    {
        1 => "Знакомый",
        2 => "Приятель 🌸",
        3 => "Хороший друг ⭐",
        4 => "Лучший друг 💖",
        _ => "Родная душа 👑"
    };

    public AffectionManager()
    {
        _saveFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pet_stats.json");
        LoadStats();
    }

    public void AddPetting(bool isFulfillingWish = false)
    {
        if (isFulfillingWish)
        {
            Happiness = Math.Clamp(Happiness + 25, 0, 100);
            AddExp(15); // Бонус за исполнение желания
        }
        else
        {
            Happiness = Math.Clamp(Happiness + 6, 0, 100);
            AddExp(2); // Поглаживание дает умеренный опыт
        }
        SaveStats();
        StatsChanged?.Invoke();
    }

    public void AddFeeding(string foodName)
    {
        Happiness = Math.Clamp(Happiness + 12, 0, 100);
        AddExp(5); // Кормление дает +5 XP
        SaveStats();
        StatsChanged?.Invoke();
    }

    public void AddActiveTime(double deltaSeconds)
    {
        if (deltaSeconds <= 0) return;

        _activeTimeAccumulator += deltaSeconds;
        // Каждые 5 минут (300 сек) активного нахождения на экране дает 1 XP
        if (_activeTimeAccumulator >= 300.0)
        {
            _activeTimeAccumulator -= 300.0;
            AddExp(1);
        }
    }

    public void UpdateIdleDecay(double deltaSeconds)
    {
        // Медленное снижение настроения: -1% за 4 минуты при бездействии, но не ниже 25%
        if (Happiness > 25)
        {
            Happiness -= (deltaSeconds / 240.0);
            if (Happiness < 25) Happiness = 25;
            StatsChanged?.Invoke();
        }
    }

    private void AddExp(int amount)
    {
        if (amount <= 0 || Level >= 5) return;

        Experience += amount;

        while (Level < 5 && Experience >= ExpForNextLevel)
        {
            Experience -= ExpForNextLevel;
            Level++;
            LevelUp?.Invoke(Level);
        }

        SaveStats();
        StatsChanged?.Invoke();
    }

    public string GetProgressString()
    {
        if (Level >= 5) return "[MAX 👑]";
        return $"[{Experience}/{ExpForNextLevel} XP]";
    }

    public string GetHappinessBar()
    {
        int hearts = (int)Math.Round(Happiness / 20.0);
        hearts = Math.Clamp(hearts, 0, 5);
        return string.Concat(System.Linq.Enumerable.Repeat("💖", hearts)) +
               string.Concat(System.Linq.Enumerable.Repeat("🤍", 5 - hearts)) +
               $" {(int)Happiness}%";
    }

    public void ResetProgress()
    {
        Level = 1;
        Experience = 0;
        Happiness = 75.0;
        _activeTimeAccumulator = 0;
        SaveStats();
        StatsChanged?.Invoke();
    }

    public void SetMaxLevel()
    {
        Level = 5;
        Experience = 0;
        Happiness = 100.0;
        SaveStats();
        StatsChanged?.Invoke();
    }

    private void SaveStats()
    {
        try
        {
            var data = new SavedPetStats
            {
                Level = Level,
                Experience = Experience,
                Happiness = Math.Round(Happiness, 1)
            };
            string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_saveFilePath, json);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка сохранения статистики: {ex.Message}");
        }
    }

    private void LoadStats()
    {
        try
        {
            if (File.Exists(_saveFilePath))
            {
                string json = File.ReadAllText(_saveFilePath);
                var data = JsonSerializer.Deserialize<SavedPetStats>(json);
                if (data != null)
                {
                    Level = Math.Clamp(data.Level, 1, 5);
                    Experience = Math.Max(0, data.Experience);
                    Happiness = Math.Clamp(data.Happiness, 10.0, 100.0);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Ошибка загрузки статистики: {ex.Message}");
        }
    }

    private class SavedPetStats
    {
        public int Level { get; set; } = 1;
        public int Experience { get; set; } = 0;
        public double Happiness { get; set; } = 75.0;
    }
}
