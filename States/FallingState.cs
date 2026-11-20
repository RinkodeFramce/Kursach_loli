using System.Windows;
using Loli_doll.Core;

namespace Loli_doll.States;

public class FallingState : IPetState
{
    private readonly PetController _controller;
    private double _velocityY = 0;
    private const double Gravity = 1800; // пикселей / сек^2
    private double _floorY;
    private bool _landed = false;

    public string Name => "Падает вниз";

    public FallingState(PetController controller)
    {
        _controller = controller;
    }

    public void Enter()
    {
        _landed = false;
        _controller.SetAngerMark(false);
        _controller.PlayAnimation("jump", loop: true);
        _velocityY = 150;

        var workArea = SystemParameters.WorkArea;
        _floorY = workArea.Bottom - _controller.WindowHeight;
    }

    public void Update(double deltaTime)
    {
        if (_landed) return;

        _velocityY += Gravity * deltaTime;
        double currentTop = _controller.WindowTop;
        double newTop = currentTop + _velocityY * deltaTime;

        if (newTop >= _floorY)
        {
            _landed = true;
            _controller.WindowTop = _floorY;
            // Мягкое приземление с анимацией пружинящего отскока
            _controller.PlayAnimation("bounce", loop: false, onComplete: () =>
            {
                _controller.ChangeState(new SittingIdleState(_controller));
            });
        }
        else
        {
            _controller.WindowTop = newTop;
        }
    }

    public void Exit()
    {
    }
}
