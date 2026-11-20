using System;
using Loli_doll.Core;

namespace Loli_doll.States;

public class CustomAnimationState : IPetState
{
    private readonly PetController _controller;
    private readonly string _clipName;
    private readonly string _displayName;
    private readonly int _repeatCount;
    private int _currentRepeat = 0;

    public string Name => _displayName;

    public CustomAnimationState(PetController controller, string clipName, string displayName, int repeatCount = 1)
    {
        _controller = controller;
        _clipName = clipName;
        _displayName = displayName;
        _repeatCount = Math.Max(1, repeatCount);
    }

    public void Enter()
    {
        _currentRepeat = 0;
        _controller.SetAngerMark(false);
        PlayNext();
    }

    private void PlayNext()
    {
        _controller.PlayAnimation(_clipName, loop: false, onComplete: () =>
        {
            _currentRepeat++;
            if (_currentRepeat < _repeatCount)
            {
                PlayNext();
            }
            else
            {
                _controller.ChangeState(new SittingIdleState(_controller));
            }
        });
    }

    public void Update(double deltaTime)
    {
    }

    public void Exit()
    {
    }
}
