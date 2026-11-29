using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Loli_doll.States;

namespace Loli_doll.Core;

public class PetController
{
    private readonly MainWindow _view;
    private IPetState _currentState;
    private readonly DispatcherTimer _timer;
    private DateTime _lastTick;

    // Таймер желаний (каждые 30-40 минут)
    private static readonly Random _rnd = new();
    private double _wishCountdown = 1800; // в секундах: 30-40 мин
    private bool _isWishing = false;

    // Антиспам-таймеры
    private DateTime _lastPetTime = DateTime.MinValue;
    private DateTime _lastFeedTime = DateTime.MinValue;

    // Проигрыватель анимаций
    private AnimationClip? _currentClip;
    private int _currentFrame = 0;
    private double _frameTimerMs = 0;
    private bool _loopAnimation = true;
    private Action? _onAnimationComplete;

    public event Action<IPetState>? StateChanged;

    public IPetState CurrentState => _currentState;
    public bool IsWishing => _isWishing;

    public double WindowTop
    {
        get => _view.WindowTop;
        set => _view.WindowTop = value;
    }

    public double WindowLeft
    {
        get => _view.WindowLeft;
        set => _view.WindowLeft = value;
    }

    public double WindowHeight => _view.WindowHeight;

    public PetController(MainWindow view)
    {
        _view = view;
        _currentState = new SittingIdleState(this);

        AffectionManager.Instance.LevelUp += OnLevelUp;

        _timer = new DispatcherTimer(DispatcherPriority.Send)
        {
            Interval = TimeSpan.FromMilliseconds(25)
        };
        _timer.Tick += OnTick;
    }

    private void OnLevelUp(int newLevel)
    {
        _view.SpawnLevelUpFanfare(newLevel);
        PlayCustomAnimation("celebrate", $"Новый уровень дружбы: {AffectionManager.Instance.FriendshipTitle}!", repeat: 1);
    }

    public void Start()
    {
        SpriteSheetManager.Instance.Load();
        _lastTick = DateTime.Now;
        _wishCountdown = _rnd.Next(1800, 2400); // 30-40 минут
        _currentState.Enter();
        StateChanged?.Invoke(_currentState);
        _timer.Start();
    }

    public void ChangeState(IPetState newState)
    {
        _currentState.Exit();
        _currentState = newState;
        _currentState.Enter();
        StateChanged?.Invoke(_currentState);
    }

    public void PlayAnimation(string clipName, bool loop = true, Action? onComplete = null)
    {
        var clip = SpriteSheetManager.Instance.GetClip(clipName);
        if (clip != null && clip.FrameCount > 0)
        {
            _currentClip = clip;
            _currentFrame = 0;
            _frameTimerMs = 0;
            _loopAnimation = loop;
            _onAnimationComplete = onComplete;
            _view.UpdateSprite(clip.Frames[0]);
        }
        else
        {
            onComplete?.Invoke();
        }
    }

    public void PlayCustomAnimation(string clipName, string displayName, int repeat = 1)
    {
        if (!AffectionManager.Instance.IsAnimationUnlocked(clipName))
        {
            int req = AffectionManager.GetRequiredLevel(clipName);
            _view.ShowNotification("🔒 Анимация заблокирована", $"Анимация откроется на {req} уровне дружбы ({AffectionManager.Instance.FriendshipTitle})!");
            return;
        }
        if (clipName.Equals("love", StringComparison.OrdinalIgnoreCase))
        {
            _view.SpawnHeartsBurst();
        }
        ChangeState(new CustomAnimationState(this, clipName, displayName, repeat));
    }

    public void SetSprite(ImageSource source)
    {
        _view.UpdateSprite(source);
    }

    public void SetAngerMark(bool visible)
    {
        _view.SetAngerMark(visible);
    }

    public void SetWishBubble(bool visible)
    {
        _view.SetWishBubble(visible);
    }

    public void TriggerWish()
    {
        _isWishing = true;
        _view.SetWishBubble(true);
        StateChanged?.Invoke(_currentState);
    }

    public void TriggerWishForTest()
    {
        TriggerWish();
    }

    public void Pet()
    {
        var now = DateTime.Now;
        if ((now - _lastPetTime).TotalSeconds < 2.0)
        {
            return; // Защита от спама кликов
        }
        _lastPetTime = now;

        bool wasWishing = _isWishing;
        _isWishing = false;
        _wishCountdown = _rnd.Next(1800, 2400); // Снова через 30-40 минут
        _view.SetWishBubble(false);
        _view.SpawnHeartsBurst();
        AffectionManager.Instance.AddPetting(isFulfillingWish: wasWishing);
        PlayCustomAnimation("love", wasWishing ? "Счастлива! (Исполнили желание ❤️)" : "Мурчит от ласки ❤️", repeat: 1);
    }

    public void Feed(string foodType)
    {
        WakeUp();
        var now = DateTime.Now;
        if ((now - _lastFeedTime).TotalSeconds < 2.5)
        {
            _view.ShowNotification("🌸 Сыта", "Она еще кушает предыдущее угощение!");
            return;
        }
        _lastFeedTime = now;

        string foodTitle = foodType switch
        {
            "apple" => "яблоко 🍎",
            "cookie" => "печенье 🍪",
            "cake" => "кусочек торта 🎂",
            _ => "лакомство 🍴"
        };

        AffectionManager.Instance.AddFeeding(foodTitle);
        _view.SpawnFoodAnimation(foodType);

        // Проигрываем анимацию еды (11 кадров), затем радость
        PlayAnimation("eat", loop: false, onComplete: () =>
        {
            _view.SpawnFoodCrumbs();
            PlayCustomAnimation("joy", $"С аппетитом съела {foodTitle}!", repeat: 1);
        });
    }

    public void ToggleSleep()
    {
        if (_currentState is SleepingState sleep)
        {
            sleep.WakeUp();
        }
        else
        {
            ChangeState(new SleepingState(this));
        }
    }

    public void WakeUp()
    {
        if (_currentState is SleepingState sleep)
        {
            sleep.WakeUp();
        }
    }

    public void SetSleeping(bool sleeping)
    {
        StateChanged?.Invoke(_currentState);
    }

    public void SpawnZzzParticle()
    {
        _view.SpawnZzzParticle();
    }

    public void ApplyShake(double offset)
    {
        _view.ApplyShake(offset);
    }

    public void StartDragging()
    {
        WakeUp();
        _view.SetWishBubble(false);
        ChangeState(new DraggingState(this));
    }

    public void StopDragging()
    {
        var workArea = SystemParameters.WorkArea;
        double floorY = workArea.Bottom - _view.WindowHeight;

        if (_view.WindowTop < floorY - 15)
        {
            ChangeState(new FallingState(this));
        }
        else
        {
            _view.WindowTop = floorY;
            ChangeState(new SittingIdleState(this));
            if (_isWishing) _view.SetWishBubble(true);
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        var delta = (now - _lastTick).TotalSeconds;
        _lastTick = now;

        // Обновление таймера простоя и автосна
        double idleSec = IdleDetector.GetIdleSeconds();
        if (_currentState is SleepingState sleepState)
        {
            // Пробуждение при активности пользователя (движение мыши или нажатие клавиши)
            if (idleSec < 1.5)
            {
                sleepState.WakeUp();
            }
        }
        else if (_currentState is SittingIdleState)
        {
            // Автоматическое засыпание при 15 минутах простоя или ночью при > 90 сек простоя
            if (idleSec >= 900 || (IdleDetector.IsNightTime() && idleSec >= 90))
            {
                ChangeState(new SleepingState(this));
            }
        }

        // Обновление реакции на музыку
        AudioMonitor.Instance.Update(delta);
        if (AudioMonitor.Instance.IsEnabled && _currentState is SittingIdleState && !_isWishing)
        {
            if (AudioMonitor.Instance.IsMusicPlaying)
            {
                // Пританцовываем под играющую музыку в зависимости от уровня дружбы
                int lvl = AffectionManager.Instance.Level;
                string musicAnim = lvl switch
                {
                    >= 3 => (_rnd.Next(2) == 0) ? "dance" : "happysway",
                    >= 2 => "happysway",
                    _ => "nod" // На 1 уровне просто скромно кивает в такт музыке
                };

                if (_currentClip?.Name != musicAnim && _currentClip?.Name != "dance" && _currentClip?.Name != "happysway" && _currentClip?.Name != "nod")
                {
                    PlayAnimation(musicAnim, loop: true);
                }
            }
            else if (_currentClip?.Name == "dance" || _currentClip?.Name == "happysway" || _currentClip?.Name == "nod")
            {
                // Музыка остановилась - возвращаемся к обычному сидению
                PlayAnimation("sit", loop: true);
            }
        }

        // Обновление реакции на быстрый набор текста (кодинг / конспекты)
        TypingMonitor.Instance.Update();
        if (TypingMonitor.Instance.IsEnabled && _currentState is SittingIdleState && !_isWishing)
        {
            if (TypingMonitor.Instance.IsTypingFast && _currentClip?.Name != "cheer" && _currentClip?.Name != "clap" && _currentClip?.Name != "joy" && _currentClip?.Name != "nod")
            {
                int lvl = AffectionManager.Instance.Level;
                string cheerAnim = lvl switch
                {
                    >= 4 => (_rnd.Next(2) == 0) ? "cheer" : "celebrate",
                    >= 3 => "clap",
                    >= 2 => "joy",
                    _ => "nod" // На 1 уровне скромно кивает
                };
                PlayCustomAnimation(cheerAnim, "Подбадривает вас во время работы! ✨", repeat: 1);
            }
        }

        // Естественное медленное снижение сытости и учет времени
        AffectionManager.Instance.UpdateIdleDecay(delta);
        AffectionManager.Instance.AddActiveTime(delta);

        // Таймер желаний (каждые 30-40 минут в состоянии покоя)
        if (!_isWishing && _currentState is SittingIdleState)
        {
            _wishCountdown -= delta;
            if (_wishCountdown <= 0)
            {
                TriggerWish();
            }
        }

        // Обновление кадров текущей анимации
        if (_currentClip != null && _currentClip.FrameCount > 0)
        {
            _frameTimerMs += delta * 1000.0;
            int delay = (_currentFrame < _currentClip.DelaysMs.Length) ? _currentClip.DelaysMs[_currentFrame] : 200;
            if (_frameTimerMs >= delay)
            {
                _frameTimerMs -= delay;
                _currentFrame++;
                if (_currentFrame >= _currentClip.FrameCount)
                {
                    if (_loopAnimation)
                    {
                        _currentFrame = 0;
                    }
                    else
                    {
                        _currentFrame = _currentClip.FrameCount - 1;
                        var callback = _onAnimationComplete;
                        _onAnimationComplete = null;
                        callback?.Invoke();
                    }
                }

                if (_currentClip != null && _currentFrame < _currentClip.Frames.Length)
                {
                    _view.UpdateSprite(_currentClip.Frames[_currentFrame]);
                }
            }
        }

        _currentState.Update(delta);
    }
}
