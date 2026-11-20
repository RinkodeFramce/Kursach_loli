using Loli_doll.Core;

namespace Loli_doll.States;

public class DraggingState : IPetState
{
    private readonly PetController _controller;
    private double _timeInAir = 0;
    private double _shakeTimer = 0;
    private int _shakeDir = 1;
    private bool _phase2Entered = false;

    public string Name => "В воздухе (Злится 💢)";

    public DraggingState(PetController controller)
    {
        _controller = controller;
    }

    public void Enter()
    {
        _timeInAir = 0;
        _shakeTimer = 0;
        _shakeDir = 1;
        _phase2Entered = false;

        _controller.SetAngerMark(false);
        _controller.PlayAnimation("jump", loop: true);
    }

    public void Update(double deltaTime)
    {
        _timeInAir += deltaTime;

        // Фаза 1 (< 0.4 сек): персонаж поджат в воздухе
        if (_timeInAir < 0.4)
        {
            // остаемся в jump
        }
        // Фаза 2 (> 0.4 сек): возмущенное брыкание, дрожь и значок злости
        else
        {
            if (!_phase2Entered)
            {
                _phase2Entered = true;
                _controller.SetAngerMark(true);
                _controller.PlayAnimation("shiver", loop: true);
            }

            _shakeTimer += deltaTime;
            if (_shakeTimer >= 0.06)
            {
                _shakeTimer = 0;
                _shakeDir = -_shakeDir;
                _controller.ApplyShake(_shakeDir * 2.5);
            }
        }
    }

    public void Exit()
    {
        _controller.SetAngerMark(false);
        _controller.ApplyShake(0);
    }
}
