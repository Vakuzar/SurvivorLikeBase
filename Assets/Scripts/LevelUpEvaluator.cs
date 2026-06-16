using UnityEngine;

public class LevelUpEvaluator : MonoBehaviour
{
    [SerializeField] private IntVariable experience;
    [SerializeField] private IntListVariable levels;
    [SerializeField] private IntVariable curentLevel;
    [SerializeField] private GameEvent onLevelUp;

    private void Start()
    {
        experience.Value = 0; // Initialize experience
        curentLevel.Value = 0; // Initialize current level
    }


    // Update is called once per frame
    void Update()
    {
        
        if (experience.Value >= levels.ValueList[curentLevel.Value])
        {

            if (curentLevel.Value > 0)
            {
                onLevelUp.Raise();
                
            }
            
            curentLevel.Increment();

        }
       
        
    }
}
