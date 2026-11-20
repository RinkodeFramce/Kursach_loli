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

    // Проигрыватель анимаций
    private AnimationClip? _currentClip;
    private int _currentFrame = 0;
    private double _frameTimerMs = 0;
    private bool _loopAnimation = true;
    private Action? _onAnimationComplete;

    public event Action<IPetState>? StateChanged;

    public IPetState CurrentState => _currentState;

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

        _timer = new DispatcherTimer(DispatcherPriority.Send)
        {
            Interval = TimeSpan.FromMilliseconds(25)
        };
        _timer.Tick += OnTick;
    }

    public void Start()
    {
        SpriteSheetManager.Instance.Load();
        _lastTick = DateTime.Now;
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
    }

    public void PlayCustomAnimation(string clipName, string displayName, int repeat = 1)
    {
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

    public void ApplyShake(double offset)
    {
        _view.ApplyShake(offset);
    }

    public void StartDragging()
    {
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
        }
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = DateTime.Now;
        var delta = (now - _lastTick).TotalSeconds;
        _lastTick = now;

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
