// 引入 Unity 组件基础类型。
/*
 * 控制玩家攻击生成的直线投射物移动与碰撞销毁。
 */
using System;
using UnityEngine;

// 管理玩家攻击牌生成的最小直线投射物。
public sealed class PlayerProjectile : MonoBehaviour
{
    // 配置投射物的固定移动速度。
    [Header("飞行速度")]
    [SerializeField] private float speed = 12f;
    // 配置投射物预留给敌人生命模型的伤害数值。
    [Header("伤害")]
    [SerializeField] private int damage = 10;
    // 配置投射物在未命中时的最大存活时间。
    [Header("最大存活时间")]
    [SerializeField] private float lifetime = 3f;

    // 保存归一化后的飞行方向。
    private Vector2 direction;
    // 保存剩余存活时间。
    private float remainingLifetime;
    // 记录本枚投射物是否已经处理过有效命中。
    private bool hasImpacted;

    // 提供投射物伤害的只读访问。
    public int Damage => damage;
    // 提供投射物飞行方向的只读访问。
    public Vector2 Direction => direction;
    public event Action EnemyKilled;

    // 初始化本次投射物的存活时间。
    private void Awake()
    {
        // 限制生命周期不小于零。
        remainingLifetime = Mathf.Max(0f, lifetime);
    }

    // 沿已配置方向推进投射物。
    private void Update()
    {
        // 未启动的投射物不移动。
        if (direction.sqrMagnitude <= Mathf.Epsilon)
        {
            // 结束本帧更新。
            return;
        }

        // 沿飞行方向推进投射物。
        transform.position += (Vector3)(direction * speed * Time.deltaTime);
        // 扣除本帧经过的时间。
        remainingLifetime -= Time.deltaTime;
        // 生命周期结束时销毁投射物。
        if (remainingLifetime <= 0f)
        {
            // 销毁当前投射物物体。
            Destroy(gameObject);
        }
    }

    // 用归一化方向启动投射物。
    public void Launch(Vector2 launchDirection)
    {
        // 归一化有效方向并保留零方向。
        direction = launchDirection.sqrMagnitude > Mathf.Epsilon ? launchDirection.normalized : Vector2.zero;
    }

    // 用攻击牌配置的伤害启动本次投射物。
    public void Launch(Vector2 launchDirection, int configuredDamage)
    {
        // 限制本次投射物伤害不小于零。
        damage = Mathf.Max(0, configuredDamage);
        // 复用已有方向初始化逻辑。
        Launch(launchDirection);
    }

    // 在命中敌人或路障时结束本枚投射物。
    private void OnTriggerEnter2D(Collider2D other)
    {
        // 只在有效命中时销毁本枚投射物。
        if (!HandleImpact(other))
        {
            // 当前碰撞不结束投射物。
            return;
        }

        // 命中有效目标后销毁投射物。
        Destroy(gameObject);
    }

    // 对敌人或路障结算一次有效命中。
    private bool HandleImpact(Collider2D other)
    {
        // 已处理命中或缺少碰撞体时不再结算。
        if (hasImpacted || other == null)
        {
            // 报告本次命中无效。
            return false;
        }

        // 优先读取碰撞体所在敌人的生命组件。
        EnemyHealth enemyHealth = other.GetComponentInParent<EnemyHealth>();
        // 命中敌人时结算本枚投射物伤害。
        if (enemyHealth != null)
        {
            // 标记本枚投射物已完成命中。
            hasImpacted = true;
            bool wasAlive = !enemyHealth.IsDead;
            // 将配置伤害交给敌人生命系统处理。
            enemyHealth.TryTakeDamage(damage);
            if (wasAlive && enemyHealth.IsDead)
            {
                EnemyKilled?.Invoke();
            }
            // 报告敌人命中有效。
            return true;
        }

        // 正式墙体、正式实体掩体和旧灰盒路障会阻挡投射物但不结算敌人伤害。
        if (ProjectileBlocker.IsBlocked(other))
        {
            // 标记本枚投射物已完成命中。
            hasImpacted = true;
            // 报告路障命中有效。
            return true;
        }

        // 报告无关碰撞无效。
        return false;
    }
}
