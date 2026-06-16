using UnityEngine;

public class EnemySettings : MonoBehaviour
{
    public int health = 100;
    public int damage = 10;
    public float speed = 5f;
    public float attackRange = 2f;
    public int experiencePoints = 1;
    
    
    public MeshRenderer enemyMeshRenderer;
    public MeshFilter enemyMeshFilter;
    
}
