using System;
using Loli_doll.Core;

namespace Loli_doll.States;

public class SleepingState : IPetState
{
    private readonly PetController _controller;
    private double _zzzTimer = 0;

    public string Name => "Спит 💤 (Zzz)";

    public SleepingState(PetController controller)
    {
        _controller = controller;
    }

    public void Enter()
    {
        _zzzTimer = 0;
        _controller.SetAngerMark(false);
        _controller.SetWishBubble(false);
        _controller.PlayAnimation("sit", loop: true);
        _controller.SetSleeping(true);
    }

    public void Update(double deltaTime)
    {
        _zzzTimer += deltaTime;
        if (_zzzTimer >= 1.6)
        {
            _zzzTimer = 0;
            _controller.SpawnZzzParticle();
        }
    }

    public void WakeUp()
    {
        _controller.SetSleeping(false);
        _controller.PlayCustomAnimation("standtall", "Проснулась! (Потягивается 🥱)", repeat: 1);
    }

    public void Exit()
    {
        _controller.SetSleeping(false);
    }
}
