using UnityEngine;
using System.Collections;

public class GameobjectListVariableRegister : MonoBehaviour
{
    [SerializeField] private GameObjectListVariable gameObjectListVariable;
    [SerializeField] private bool registerOnEnable = true;
    [SerializeField] private float delay = 0f;
    [SerializeField] private BoolVariable conditionVariable;
    
    
    private void Start()
    {
        if (!registerOnEnable)
        {
            return;
        }

        if (conditionVariable == null)
        {
            if (delay > 0f)
            {
                Invoke(nameof(Register), delay);
            }
            else
            {
                Register();
            }
        }
        else
        {
            StartCoroutine(WaitForCondition());
        }
    }
    
    private IEnumerator WaitForCondition()
    {
        while (!conditionVariable.Value)
        {
            yield return null;
        }

        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        Register();
    }
    
    private void OnDisable()
    {
        if (registerOnEnable)
        {
            Unregister();
        }
    }
    
    public void Register()
    {
        if (gameObjectListVariable != null)
        {
            gameObjectListVariable.value.Add(gameObject);
        }
    }
    
    public void Unregister()
    {
        if (gameObjectListVariable != null)
        {
            gameObjectListVariable.value.Remove(gameObject);
        }
    }
}