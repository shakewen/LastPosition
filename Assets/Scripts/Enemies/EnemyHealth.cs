/*
 * 读取敌人配置的生命值，处理一次伤害、死亡与波次完成通知。
 */
using System;
using UnityEngine;

// 管理单个敌人的生命与死亡流程。
public sealed class EnemyHealth : MonoBehaviour
{
    // 缓存同一对象上的正式敌人运行时配置。
    private EnemyRuntime enemyRuntime;
    // 缓存可选的生命周期灰盒效果。
    private EnemyLifecycleEffect lifecycleEffect;
    // 缓存死亡时需要关闭的全部碰撞体。
    private Collider2D[] colliders;
    // 保存本实例的最大生命。
    private int maxHealth;
    // 保存本实例的当前生命。
    private int currentHealth;
    // 记录死亡流程是否已经开始。
    private bool isDead;

    // 提供当前生命的只读访问。
    public int CurrentHealth => currentHealth;
    // 提供最大生命的只读访问。
    public int MaxHealth => maxHealth;
    // 提供是否已经死亡的只读访问。
    public bool IsDead => isDead;
    // 在死亡效果完成后通知波次控制器。
    public event Action<EnemyHealth> Died;

    // 初始化运行时依赖与本实例生命。
    private void Awake()
    {
        // 获取同一对象上的正式敌人运行时配置。
        enemyRuntime = GetComponent<EnemyRuntime>();
        // 获取可选生命周期效果组件。
        lifecycleEffect = GetComponent<EnemyLifecycleEffect>();
        // 缓存同一对象与子物体上的全部碰撞体。
        colliders = GetComponentsInChildren<Collider2D>(true);
        // 按当前敌人配置初始化满生命。
        ResetHealth();
    }

    // 按正式 EnemyRuntime 的当前值恢复满生命。
    public void ResetHealth()
    {
        maxHealth = enemyRuntime == null ? 1 : enemyRuntime.ResolveMaxHealth;
        // 保证任何配置下至少拥有一点生命。
        maxHealth = Mathf.Max(1, maxHealth);
        // 将当前生命恢复到最大值。
        currentHealth = maxHealth;
        // 清除上一轮死亡标记。
        isDead = false;
    }

    // 尝试对敌人结算一次非负伤害。
    public bool TryTakeDamage(int damage)
    {
        // 已死亡或无效伤害时不改变状态。
        if (isDead || damage <= 0)
        {
            // 报告本次伤害没有生效。
            return false;
        }

        // 扣除伤害且不允许低于零。
        currentHealth = Mathf.Max(0, currentHealth - damage);
        // 生命仍大于零时只完成本次受伤。
        if (currentHealth > 0)
        {
            // 报告本次伤害已生效。
            return true;
        }

        // 开始一次且仅一次的死亡流程。
        BeginDeath();
        // 报告本次致命伤害已生效。
        return true;
    }

    // 停止敌人行为与碰撞并播放死亡效果。
    private void BeginDeath()
    {
        // 防御重复调用死亡流程。
        if (isDead)
        {
            // 结束重复死亡调用。
            return;
        }

        // 标记敌人已经死亡。
        isDead = true;
        if (lifecycleEffect != null)
        {
            lifecycleEffect.PlayDeath(CompleteDeath);
            return;
        }

        DisableFormalBehaviour();
        foreach (Collider2D item in colliders)
        {
            if (item != null)
            {
                item.enabled = false;
            }
        }

        CompleteDeath();
    }

    private void DisableFormalBehaviour()
    {
        EnemyBodyMotor motor = GetComponent<EnemyBodyMotor>();
        if (motor != null)
        {
            motor.Stop();
            motor.enabled = false;
        }

        RangedEnemyBrain rangedBrain = GetComponent<RangedEnemyBrain>();
        if (rangedBrain != null)
        {
            rangedBrain.enabled = false;
        }

        PursuitEnemyBrain pursuitBrain = GetComponent<PursuitEnemyBrain>();
        if (pursuitBrain != null)
        {
            pursuitBrain.enabled = false;
        }

        EnemyRangedWeapon weapon = GetComponent<EnemyRangedWeapon>();
        if (weapon != null)
        {
            weapon.enabled = false;
        }

        foreach (EnemyContactHitbox hitbox in GetComponentsInChildren<EnemyContactHitbox>(true))
        {
            hitbox.enabled = false;
        }
    }

    // 在死亡效果结束后通知波次并销毁本实例。
    private void CompleteDeath()
    {
        // 通知订阅者本敌人已完成死亡流程。
        Died?.Invoke(this);
        // 在播放模式下延后销毁场景实例。
        if (Application.isPlaying)
        {
            // 销毁当前敌人实例。
            Destroy(gameObject);
        }
        else
        {
            // 编辑模式测试中立即销毁当前敌人实例。
            DestroyImmediate(gameObject);
        }
    }
}
