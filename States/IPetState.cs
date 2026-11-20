namespace Loli_doll.States;

public interface IPetState
{
    string Name { get; }
    void Enter();
    void Update(double deltaTime);
    void Exit();
}
