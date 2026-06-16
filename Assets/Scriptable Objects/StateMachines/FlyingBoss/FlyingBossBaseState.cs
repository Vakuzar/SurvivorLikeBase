
public abstract class FlyingBossBaseState
{
         
    public abstract void EnterState(FlyingBossStateMachine flyingBossStateMachine);
    public abstract void UpdateState(FlyingBossStateMachine flyingBossStateMachine);
    
    public abstract void FixedUpdateState(FlyingBossStateMachine flyingBossStateMachine);
    public abstract void ExitState(FlyingBossStateMachine flyingBossStateMachine);

}
