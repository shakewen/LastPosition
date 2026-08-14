/*
 * 管理敌人弹体的飞行、命中与对象池回收。
 */
using UnityEngine;

public sealed class EnemyProjectile : MonoBehaviour
{
    [Header("弹体最长存活时间")]
    [SerializeField, Min(0.1f)] private float maxLifetime = 5f;

    private Vector2 direction;
    private float speed;
    private int damage;
    private bool hasImpacted;
    private float remainingLifetime;
    private EnemyProjectile poolPrefab;

    public void Launch(Vector2 launchDirection, float launchSpeed, int launchDamage)
    {
        direction = launchDirection.sqrMagnitude > Mathf.Epsilon ? launchDirection.normalized : Vector2.zero;
        speed = Mathf.Max(0f, launchSpeed);
        damage = Mathf.Max(0, launchDamage);
        remainingLifetime = Mathf.Max(0.1f, maxLifetime);
        hasImpacted = false;
    }

    public void Recycle()
    {
        hasImpacted = true;
        EnemyProjectilePool.Recycle(this);
    }

    internal void SetPoolPrefab(EnemyProjectile value)
    {
        poolPrefab = value;
    }

    internal EnemyProjectile PoolPrefab => poolPrefab;

    private void Update()
    {
        remainingLifetime -= Time.deltaTime;
        if (remainingLifetime <= 0f)
        {
            Recycle();
            return;
        }

        if (speed <= 0f || direction == Vector2.zero)
        {
            return;
        }

        transform.position += (Vector3)(direction * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        HandleImpact(other);
    }

    private bool HandleImpact(Collider2D other)
    {
        if (hasImpacted || other == null)
        {
            return false;
        }

        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        if (playerHealth != null)
        {
            playerHealth.TryTakeDamage(damage);
            Recycle();
            return true;
        }

        if (ProjectileBlocker.IsBlocked(other))
        {
            Recycle();
            return true;
        }

        return false;
    }
}
