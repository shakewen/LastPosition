/*
 * 在 Brain 授权后处理远程敌人的前摇、冷却和常规弹体发射。
 */
using UnityEngine;

public sealed class EnemyRangedWeapon : MonoBehaviour
{
    [Header("敌人弹体 Prefab")]
    [SerializeField] private EnemyProjectile projectilePrefab;

    private bool attackPermitted;
    private float windupElapsed;
    private float cooldownRemaining;

    public bool IsWindingUp => windupElapsed > 0f;

    public void SetAttackPermission(bool permitted)
    {
        attackPermitted = permitted;
        if (!attackPermitted)
        {
            windupElapsed = 0f;
        }
    }

    public void Tick(float deltaTime, Vector2 origin, Vector2 direction, EnemyRuntime runtime)
    {
        cooldownRemaining = Mathf.Max(0f, cooldownRemaining - Mathf.Max(0f, deltaTime));
        if (!attackPermitted || runtime == null || direction.sqrMagnitude <= Mathf.Epsilon)
        {
            return;
        }

        if (cooldownRemaining > 0f)
        {
            return;
        }

        windupElapsed += Mathf.Max(0f, deltaTime);
        if (windupElapsed < runtime.AttackWindupDuration)
        {
            return;
        }

        windupElapsed = 0f;
        cooldownRemaining = runtime.AttackCooldown;
        if (projectilePrefab == null)
        {
            return;
        }

        EnemyProjectile projectile = EnemyProjectilePool.Spawn(projectilePrefab, origin, Quaternion.identity);
        projectile.Launch(direction, runtime.ProjectileSpeed, runtime.ProjectileDamage);
    }
}
