using UnityEngine;

public class GameBootstrapper : MonoBehaviour
{
    [SerializeField] private BoolVariable[] boolVariables;

    private void Awake()
    {
        for (int i = 0; i < boolVariables.Length; i++)
        {
            boolVariables[i].ResetValue();
        }
    }
}