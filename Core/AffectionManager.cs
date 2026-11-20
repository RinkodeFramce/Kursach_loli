using System;

namespace Loli_doll.Core;

public class AffectionManager
{
    private static AffectionManager? _instance;
    public static AffectionManager Instance => _instance ??= new AffectionManager();

    public double Happiness { get; private set; } = 80.0; // 0..100%
    public int Experience { get; private set; } = 40;
    public int Level { get; private set; } = 1;

    public event Action? StatsChanged;
    public event Action<int>? LevelUp;

    public int ExpForNextLevel => Level * 100;

    public string FriendshipTitle => Level switch
    {
        1 => "Знакомый",
        2 => "Друг 🌸",
        3 => "Хороший друг ⭐",
        4 => "Лучший друг 💖",
        _ => "Родная душа 👑"
    };

    public void AddPetting()
    {
        Happiness = Math.Clamp(Happiness + 15, 0, 100);
        AddExp(12);
        StatsChanged?.Invoke();
    }

    public void AddFeeding(string foodName)
    {
        Happiness = Math.Clamp(Happiness + 25, 0, 100);
        AddExp(18);
        StatsChanged?.Invoke();
    }

    public void AddActiveTime(double seconds)
    {
        // Небольшой опыт за проведенное время вместе
        if (seconds > 0)
        {
            AddExp((int)(seconds / 60)); // 1 exp за минуту
        }
    }

    public void UpdateIdleDecay(double deltaSeconds)
    {
        // Счастье медленно снижается (-1% за 3 минуты), но не падает ниже 20%
        if (Happiness > 20)
        {
            Happiness -= (deltaSeconds / 180.0);
            if (Happiness < 20) Happiness = 20;
        }
    }

    private void AddExp(int amount)
    {
        if (amount <= 0) return;
        Experience += amount;
        while (Experience >= ExpForNextLevel && Level < 5)
        {
            Experience -= ExpForNextLevel;
            Level++;
            LevelUp?.Invoke(Level);
        }
        StatsChanged?.Invoke();
    }

    public string GetHappinessBar()
    {
        int hearts = (int)Math.Round(Happiness / 20.0);
        hearts = Math.Clamp(hearts, 0, 5);
        return string.Concat(System.Linq.Enumerable.Repeat("💖", hearts)) +
               string.Concat(System.Linq.Enumerable.Repeat("🤍", 5 - hearts)) +
               $" {(int)Happiness}%";
    }

    public bool IsAnimationUnlocked(string clipName)
    {
        return clipName switch
        {
            "celebrate" or "piglindance" => Level >= 3,
            "clap" or "cheer" => Level >= 2,
            "totem" or "goldenapple" or "levelup" => Level >= 4,
            _ => true
        };
    }
}
