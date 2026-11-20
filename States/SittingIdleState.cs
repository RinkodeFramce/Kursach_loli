using System;
using Loli_doll.Core;

namespace Loli_doll.States;

public class SittingIdleState : IPetState
{
    private readonly PetController _controller;
    private double _idleTimer = 0;
    private double _nextFlourishTime;
    private static readonly Random _rnd = new();
    private static readonly string[] FlourishClips = { "wave", "happysway", "nod", "idlesway" };

    public string Name => "Сидит (Idle)";

    public SittingIdleState(PetController controller)
    {
        _controller = controller;
        _nextFlourishTime = _rnd.Next(15, 30);
    }

    public void Enter()
    {
        _controller.SetAngerMark(false);
        _controller.PlayAnimation("sit", loop: true);
        if (_controller.IsWishing)
        {
            _controller.SetWishBubble(true);
        }
        _idleTimer = 0;
        _nextFlourishTime = _rnd.Next(15, 30);
    }

    public void Update(double deltaTime)
    {
        _idleTimer += deltaTime;
        if (_idleTimer >= _nextFlourishTime)
        {
            _idleTimer = 0;
            _nextFlourishTime = _rnd.Next(15, 35);

            string flourish = FlourishClips[_rnd.Next(FlourishClips.Length)];
            _controller.PlayAnimation(flourish, loop: false, onComplete: () =>
            {
                if (_controller.CurrentState == this)
                {
                    _controller.PlayAnimation("sit", loop: true);
                }
            });
        }
    }

    public void Exit()
    {
    }
}
