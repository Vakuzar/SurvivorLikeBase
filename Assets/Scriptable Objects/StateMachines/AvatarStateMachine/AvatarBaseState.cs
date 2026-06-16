using UnityEngine;

public abstract class AvatarBaseState
{
       
    public abstract void EnterState(AvatarStateMachine avatarStateMachine);
    public abstract void UpdateState(AvatarStateMachine avatarStateMachine);
    
    public abstract void FixedUpdateState(AvatarStateMachine avatarStateMachine);
    public abstract void ExitState(AvatarStateMachine avatarStateMachine);


}
