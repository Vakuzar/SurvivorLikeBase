using UnityEngine;

public class BulletBehavior : MonoBehaviour
{
    [SerializeField] private IntGameStat avatarAttackPower;
    [SerializeField] private float lifetime = 3f;
    [SerializeField] private ParticleSystem explosionEffect;
    [SerializeField] private Vector3 offSetRotation = new Vector3(0, 0, 0);
    [SerializeField] private BoolVariable isBurningActive;
    [SerializeField] private BoolVariable isElectricActive;
    [SerializeField] private BoolVariable isFrostbiteActive;

    private float deactivateTime;

    private void OnEnable()
    {
        deactivateTime = Time.time + lifetime;
    }

    private void Update()
    {
        if (Time.time >= deactivateTime)
        {
            gameObject.SetActive(false);
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.TryGetComponent(out HealthComponent healthComponent))
        {
            //var hitAmount = avatarAttackPower.Evaluate() + (int) healthUpgrades.upgradeLevels[healthUpgrades.currentLevel].value;
            var hitAmount = avatarAttackPower.Evaluate();
            healthComponent.TakeDamage(
                hitAmount,
                collision.contacts[0].point,
                isBurningActive != null && isBurningActive.Value,
                Color.white,
                isElectricActive != null && isElectricActive.Value,
                isFrostbiteActive != null && isFrostbiteActive.Value);
        }

        gameObject.SetActive(false);
        

        return;

        Vector3 collisionPoint = collision.contacts[0].point;
        transform.position = collisionPoint;
        transform.rotation = Quaternion.LookRotation(-collision.contacts[0].normal);
        transform.Rotate(offSetRotation, Space.Self);

        explosionEffect.transform.SetParent(null);
        explosionEffect.Play();

        foreach (Transform child in explosionEffect.transform)
        {
            if (child.TryGetComponent(out ParticleSystem childEffect))
            {
                childEffect.Play();
            }
        }

        Invoke(nameof(ReparentExplosionEffect), 2f);
    }

    private void ReparentExplosionEffect()
    {
        explosionEffect.transform.SetParent(transform);
        explosionEffect.transform.localPosition = Vector3.zero;
        explosionEffect.transform.localRotation = Quaternion.identity;
    }
}
