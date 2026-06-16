using UnityEngine;

public enum ClusterTier
{
    Bronze,
    Silver,
    Gold,
    Platinum
}

[CreateAssetMenu(fileName = "ClusterPreset", menuName = "Scriptable Objects/Clusters/Cluster Preset")]
public class ClusterPreset : ScriptableObject
{
    [SerializeField] ClusterTier tier;
    [SerializeField] Material material;
    [SerializeField] Color baseColor = Color.white;
    [SerializeField, ColorUsage(true, true)] Color maxEmissionColor = Color.white;
    [SerializeField] float maxHealth = 1000f;
    [SerializeField] float visualScale = 1f;
    [SerializeField] int expChunkCount = 8;
    [SerializeField] float spawnWeight = 1f;
    [SerializeField] FloatVariable experienceReward;

    public ClusterTier Tier => tier;
    public Material Material => material;
    public Color BaseColor => baseColor;
    public Color MaxEmissionColor => maxEmissionColor;
    public float MaxHealth => Mathf.Max(1f, maxHealth);
    public float VisualScale => Mathf.Max(0.1f, visualScale);
    public int ExpChunkCount => Mathf.Max(1, expChunkCount);
    public float SpawnWeight => Mathf.Max(0f, spawnWeight);
    public float ExperienceReward => experienceReward != null ? experienceReward.Value : 0f;
}
