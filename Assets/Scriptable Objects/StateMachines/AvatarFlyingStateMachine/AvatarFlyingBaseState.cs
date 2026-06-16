// AvatarFlyingBaseState.cs
using UnityEngine;

public abstract class AvatarFlyingBaseState
{
    public abstract void EnterState(AvatarFlyingStateMachine stateMachine);
    public abstract void UpdateState(AvatarFlyingStateMachine stateMachine);
    public abstract void FixedUpdateState(AvatarFlyingStateMachine stateMachine);
    public abstract void ExitState(AvatarFlyingStateMachine stateMachine);
}