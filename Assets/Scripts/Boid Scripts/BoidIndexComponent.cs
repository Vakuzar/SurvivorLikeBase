using UnityEngine;

public class BoidIndexComponent : MonoBehaviour
{
    public BoidManager BoidManager;
    public int Index;
    
    
    public void SetIndex(int index)
    {
        Index = index;
    }
    
    public void SetBoidManager(BoidManager boidManager)
    {
        BoidManager = boidManager;
    }
    
    public void KillBoid()
    {
        if (BoidManager != null)
        {
           // BoidManager.KillBoid(Index);
        }
    }
}