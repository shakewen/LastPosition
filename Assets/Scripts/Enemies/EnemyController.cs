/*
 * 驱动敌人 Profile 的普通远程射击与普通近战锁点冲刺。
 */
using System.Collections.Generic;
using UnityEngine;

// 声明仅供测试房开发信息读取的敌人当前状态。
public enum EnemyDebugState
{
    // 缺少必要配置。
    Unconfigured,
    // 未触发当前行为。
    Idle,
    // 普通远程正在攻击前摇。
    RangedWindup,
    // 普通远程正在攻击冷却。
    RangedCooldown,
    // 普通近战正在沿静态路径追击。
    MeleeChasing,
    // 普通近战正在锁定冲刺目标。
    MeleeDashWindup,
    // 普通近战正在沿锁定方向冲刺。
    MeleeDashing,
    // 普通近战正在前往最后感应位置。
    MeleeLastKnown,
    // 普通近战正在短距离游走。
    MeleeWandering
}

// 控制测试房敌人的最小行为分支。
public sealed class EnemyController : MonoBehaviour
{
    // 绑定该敌人的默认数值 Profile。
    [Header("敌人默认 Profile")]
    [SerializeField] private EnemyProfile profile;
    // 绑定可选的字段级数值覆盖组件。
    [Header("字段级数值覆盖")]
    [SerializeField] private EnemyTuningOverride tuningOverride;
    // 绑定远程敌人需要追踪的玩家对象。
    [Header("玩家目标")]
    [SerializeField] private Transform player;
    // 绑定远程敌人发射的弹体 Prefab。
    [Header("敌人弹体 Prefab")]
    [SerializeField] private EnemyProjectile projectilePrefab;

    // 缓存同一对象上的灰盒精灵渲染器。
    private SpriteRenderer spriteRenderer;
    // 保存精灵在前摇外应恢复的基础颜色。
    private Color baseSpriteColor;
    // 记录是否已读取有效的基础颜色。
    private bool hasBaseSpriteColor;
    // 累计当前攻击前摇已经过的时间。
    private float windupElapsed;
    // 保存下次可开始攻击前的剩余冷却时间。
    private float cooldownRemaining;
    // 记录近战是否已经进入不可转向的冲刺阶段。
    private bool meleeIsDashing;
    // 记录近战在前摇开始时锁定的玩家位置。
    private Vector2 meleeDashTarget;
    // 保存近战冲刺期间不可改变的前进方向。
    private Vector2 meleeDashDirection;
    // 保存本次近战冲刺尚可移动的距离。
    private float meleeDashRemaining;
    // 缓存场景中唯一的静态网格寻路器。
    private StaticGridPathfinder pathfinder;
    // 保存近战当前沿用的静态网格路径。
    private List<Vector2> meleePath;
    // 记录当前路径的下一个目标节点索引。
    private int meleePathIndex;
    // 保存距离下次允许重算路径的剩余时间。
    private float meleeRepathRemaining;
    // 记录近战是否拥有最后一次感应到的玩家位置。
    private bool hasLastSensedPosition;
    // 保存玩家离开感应范围前的最后位置。
    private Vector2 lastSensedPosition;
    // 记录近战是否拥有当前随机游走目标。
    private bool hasWanderTarget;
    // 保存当前随机游走目标位置。
    private Vector2 wanderTarget;
    // 缓存近战冲刺投射使用的自身碰撞体。
    private Collider2D enemyCollider;
    // 缓存敌人的可选二维刚体。
    private Rigidbody2D enemyBody;

    // 提供 HUD 使用的当前敌人类型。
    public EnemyType DebugEnemyType => profile == null ? EnemyType.Ranged : profile.EnemyType;
    // 提供 HUD 使用的当前目标坐标。
    public Vector2 DebugTargetPosition => player == null ? Vector2.zero : player.position;
    // 提供 HUD 使用的锁点坐标。
    public Vector2 DebugLockedDashTarget => meleeDashTarget;
    // 判断 HUD 是否应显示锁点坐标。
    public bool HasDebugLockedDashTarget => meleeIsDashing || windupElapsed > 0f && profile != null && profile.EnemyType == EnemyType.Melee;
    // 提供 HUD 使用的当前敌人状态。
    public EnemyDebugState DebugState => GetDebugState();

    // 提供 EnemyHealth 使用的已解析最大生命。
    public int ResolveMaxHealth()
    {
        // 缺少 Profile 时返回最小有效生命，避免敌人无法被击杀。
        if (profile == null)
        {
            // 返回安全的最小生命。
            return 1;
        }

        // 按字段覆盖规则读取最终调参。
        EnemyTuning tuning = tuningOverride == null ? CreateProfileTuning(profile) : tuningOverride.Resolve(profile);
        // 返回至少为一的最终最大生命。
        return Mathf.Max(1, tuning.MaxHealth);
    }

    // 尝试获取同一对象上的覆盖组件。
    private void Awake()
    {
        // 已在 Inspector 绑定时保留该引用。
        if (tuningOverride == null)
        {
            // 读取同一对象上的可选覆盖组件。
            tuningOverride = GetComponent<EnemyTuningOverride>();
        }

        // 读取同一对象上的可选灰盒精灵渲染器。
        CacheBaseSpriteColor();
        // 读取同一对象上的可选敌人碰撞体。
        enemyCollider = GetComponent<Collider2D>();
        // 读取同一对象上的可选二维刚体。
        enemyBody = GetComponent<Rigidbody2D>();
        // 敌人保持运动学刚体，不接受玩家动态刚体的碰撞推动。
        if (enemyBody != null)
        {
            // 保留碰撞与接触伤害，同时由敌人自身逻辑决定位置。
            enemyBody.bodyType = RigidbodyType2D.Kinematic;
        }
    }

    // 在每帧推进当前敌人行为。
    private void Update()
    {
        // 使用本帧时间推进敌人状态。
        Tick(Time.deltaTime);
    }

    // 推进普通远程的感应、前摇与冷却状态。
    private void Tick(float deltaTime)
    {
        // Prefab 无法保存场景玩家引用时，在运行时按玩家标签解析目标。
        ResolvePlayerTarget();
        // 缺少关键引用时不执行行为。
        if (profile == null || player == null)
        {
            // 结束本次状态推进。
            return;
        }

        // 读取本帧生效的默认值与可选覆盖值。
        EnemyTuning tuning = tuningOverride == null ? CreateProfileTuning(profile) : tuningOverride.Resolve(profile);
        // 忽略负的外部测试时间。
        float elapsed = Mathf.Max(0f, deltaTime);
        // 将普通近战交给独立的锁点冲刺分支。
        if (profile.EnemyType == EnemyType.Melee)
        {
            // 推进普通近战行为。
            TickMelee(tuning, elapsed);
            // 结束本次状态推进。
            return;
        }

        // 非远程类型或缺少远程弹体时不执行当前分支。
        if (profile.EnemyType != EnemyType.Ranged || projectilePrefab == null)
        {
            // 结束本次状态推进。
            return;
        }
        // 递减攻击冷却并限制为零。
        cooldownRemaining = Mathf.Max(0f, cooldownRemaining - elapsed);
        // 冷却期间不推进新的攻击前摇。
        if (cooldownRemaining > 0f)
        {
            // 结束本次状态推进。
            return;
        }

        // 计算从敌人指向玩家的二维方向。
        Vector2 toPlayer = player.position - transform.position;
        // 玩家离开感应范围时清空未完成的前摇。
        if (toPlayer.sqrMagnitude > tuning.SensingRange * tuning.SensingRange)
        {
            // 重置攻击前摇。
            windupElapsed = 0f;
            // 恢复非前摇时的基础颜色。
            SetWindupVisual(false);
            // 结束本次状态推进。
            return;
        }

        // 玩家与敌人重合时不生成无方向弹体。
        if (toPlayer.sqrMagnitude <= Mathf.Epsilon)
        {
            // 重置攻击前摇。
            windupElapsed = 0f;
            // 恢复非前摇时的基础颜色。
            SetWindupVisual(false);
            // 结束本次状态推进。
            return;
        }

        // 累计本次攻击前摇。
        windupElapsed += elapsed;
        // 前摇未结束时继续等待。
        if (windupElapsed < tuning.AttackWindupDuration)
        {
            // 用红色提示当前正处于射击前摇。
            SetWindupVisual(true);
            // 结束本次状态推进。
            return;
        }

        // 在当前玩家方向生成一枚直线弹体。
        EnemyProjectile projectile = EnemyProjectilePool.Spawn(projectilePrefab, transform.position, Quaternion.identity);
        // 使用本次解析后的速度与独立远程伤害启动弹体。
        projectile.Launch(toPlayer, tuning.ProjectileSpeed, tuning.ProjectileDamage);
        // 发射完成后恢复基础颜色。
        SetWindupVisual(false);
        // 重置前摇以等待下一次攻击。
        windupElapsed = 0f;
        // 开始本次攻击冷却。
        cooldownRemaining = tuning.AttackCooldown;
    }

    // 推进普通近战的锁点前摇与不可转向直线冲刺。
    private void TickMelee(EnemyTuning tuning, float elapsed)
    {
        // 冲刺期间只沿已锁定方向移动。
        if (meleeIsDashing)
        {
            // 计算本帧不超过剩余距离的移动量。
            float distance = Mathf.Min(meleeDashRemaining, tuning.DashSpeed * elapsed);
            // 查询本帧冲刺路径上的静态路障。
            RaycastHit2D obstacleHit = Physics2D.CircleCast(transform.position, GetDashColliderRadius(), meleeDashDirection, distance, LayerMask.GetMask("Obstacle"));
            // 路障命中时将移动距离限制在接触点之前。
            if (obstacleHit.collider != null)
            {
                // 保留极小间隔以避免停在路障内部。
                distance = Mathf.Max(0f, obstacleHit.distance - 0.01f);
                // 标记冲刺因撞墙立即结束。
                meleeDashRemaining = 0f;
            }

            // 沿锁定方向推进敌人位置。
            transform.position += (Vector3)(meleeDashDirection * distance);
            // 扣除已完成的冲刺距离。
            meleeDashRemaining -= distance;
            // 冲刺距离用尽时结束本次冲刺。
            if (meleeDashRemaining <= Mathf.Epsilon)
            {
                // 标记近战已退出冲刺状态。
                meleeIsDashing = false;
                // 设置攻击冷却以避免立刻再次前摇。
                cooldownRemaining = tuning.AttackCooldown;
            }

            // 结束本帧冲刺推进。
            return;
        }

        // 递减冲刺结束后的攻击冷却。
        cooldownRemaining = Mathf.Max(0f, cooldownRemaining - elapsed);
        // 冷却中不开始新的冲刺前摇。
        if (cooldownRemaining > 0f)
        {
            // 结束本帧近战推进。
            return;
        }

        // 计算敌人到玩家当前坐标的向量。
        Vector2 toPlayer = player.position - transform.position;
        // 判断玩家是否处于近战感应范围内，路障不会影响此判断。
        bool canSensePlayer = toPlayer.sqrMagnitude <= tuning.SensingRange * tuning.SensingRange;
        // 感应到玩家时按当前行为分支推进。
        if (canSensePlayer)
        {
            // 保存玩家当前坐标。
            lastSensedPosition = player.position;
            // 标记最后已知位置有效。
            hasLastSensedPosition = true;
            // 玩家进入冲刺范围时开始或推进锁点前摇。
            if (toPlayer.sqrMagnitude <= tuning.DashDistance * tuning.DashDistance)
            {
                // 推进锁点冲刺前摇。
                TickMeleeDashWindup(tuning, elapsed);
                // 结束本帧近战推进。
                return;
            }

            // 超出冲刺距离时沿静态网格追击当前目标。
            MoveMeleeAlongPath(player.position, tuning, elapsed);
            // 结束本帧近战推进。
            return;
        }

        // 失去感应后清空未完成的冲刺前摇。
        windupElapsed = 0f;
        // 恢复非前摇时的基础颜色。
        SetWindupVisual(false);
        // 尚未抵达最后位置时继续沿静态网格前往该位置。
        if (hasLastSensedPosition && ((Vector2)transform.position - lastSensedPosition).sqrMagnitude > 0.01f)
        {
            // 沿静态网格前往最后一次感应到的位置。
            MoveMeleeAlongPath(lastSensedPosition, tuning, elapsed);
            // 结束本帧近战推进。
            return;
        }

        // 到达最后位置后清除已完成的目标。
        hasLastSensedPosition = false;
        // 尚无游走目标或已抵达目标时创建新的短距离目标。
        if (!hasWanderTarget || ((Vector2)transform.position - wanderTarget).sqrMagnitude <= 0.01f)
        {
            // 生成一个随机二维方向。
            Vector2 direction = UnityEngine.Random.insideUnitCircle;
            // 随机到零向量时采用固定方向。
            if (direction.sqrMagnitude <= Mathf.Epsilon)
            {
                // 使用右方向避免无目标游走。
                direction = Vector2.right;
            }

            // ponytail: 游走距离固定为 1.5，需设计差异时再公开参数。
            // 创建一个短距离静态网格游走目标。
            wanderTarget = (Vector2)transform.position + direction.normalized * 1.5f;
            // 标记游走目标有效。
            hasWanderTarget = true;
            // 清空旧路径以便计算新目标。
            meleePath = null;
        }

        // 沿静态网格走向当前游走目标。
        MoveMeleeAlongPath(wanderTarget, tuning, elapsed);
    }

    // 返回冲刺投射应使用的自身碰撞半径。
    private float GetDashColliderRadius()
    {
        // 运行时添加碰撞体时重新读取引用。
        if (enemyCollider == null)
        {
            // 获取同一对象上的二维碰撞体。
            enemyCollider = GetComponent<Collider2D>();
        }

        // 缺少碰撞体时使用零半径的中心线投射。
        if (enemyCollider == null)
        {
            // 返回中心线投射半径。
            return 0f;
        }

        // 返回包围盒较小半轴作为保守投射半径。
        return Mathf.Min(enemyCollider.bounds.extents.x, enemyCollider.bounds.extents.y);
    }

    // 将 Unity 的二维碰撞转发为一次接触伤害处理。
    private void OnCollisionEnter2D(Collision2D collision)
    {
        // 忽略缺失的碰撞数据。
        if (collision == null)
        {
            // 结束本次碰撞处理。
            return;
        }

        // 处理与对方碰撞体的玩家接触。
        HandlePlayerContact(collision.collider);
    }

    // 使用当前解析后的接触伤害结算玩家碰撞。
    private void HandlePlayerContact(Collider2D other)
    {
        // 缺少 Profile 或碰撞体时无法结算伤害。
        if (profile == null || other == null)
        {
            // 结束本次接触处理。
            return;
        }

        // 查找被接触对象上的玩家生命组件。
        PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
        // 非玩家对象不结算接触伤害。
        if (playerHealth == null)
        {
            // 结束本次接触处理。
            return;
        }

        // 解析当前 Profile 与可选覆盖中的接触伤害。
        EnemyTuning tuning = tuningOverride == null ? CreateProfileTuning(profile) : tuningOverride.Resolve(profile);
        // 委托玩家生命系统处理伤害与无敌规则。
        playerHealth.TryTakeDamage(tuning.ContactDamage);
    }

    // 推进近战冲刺开始前的锁点前摇。
    private void TickMeleeDashWindup(EnemyTuning tuning, float elapsed)
    {
        // 前摇刚开始时锁定玩家当前位置。
        if (windupElapsed <= 0f)
        {
            // 保存本次冲刺终点方向所依据的坐标。
            meleeDashTarget = player.position;
        }

        // 推进本次冲刺前摇时间。
        windupElapsed += elapsed;
        // 前摇期间显示红色提示。
        SetWindupVisual(true);
        // 前摇尚未完成时继续等待。
        if (windupElapsed < tuning.AttackWindupDuration)
        {
            // 结束本帧近战推进。
            return;
        }

        // 根据前摇开始时的锁定坐标计算固定冲刺方向。
        meleeDashDirection = meleeDashTarget - (Vector2)transform.position;
        // 锁定坐标与敌人重叠时不开始无方向冲刺。
        if (meleeDashDirection.sqrMagnitude <= Mathf.Epsilon)
        {
            // 清空本次前摇。
            windupElapsed = 0f;
            // 恢复非前摇时的基础颜色。
            SetWindupVisual(false);
            // 结束本帧近战推进。
            return;
        }

        // 固化冲刺方向以阻止后续跟踪转向。
        meleeDashDirection.Normalize();
        // 设置本次冲刺的最大移动距离。
        meleeDashRemaining = tuning.DashDistance;
        // 标记下一帧开始直线冲刺。
        meleeIsDashing = true;
        // 清空已完成的前摇。
        windupElapsed = 0f;
        // 恢复非前摇时的基础颜色。
        SetWindupVisual(false);
    }

    // 沿静态 A* 路径走向指定目标位置。
    private void MoveMeleeAlongPath(Vector2 destination, EnemyTuning tuning, float elapsed)
    {
        // 缓存当前已加载场景中的静态寻路器。
        if (pathfinder == null)
        {
            // 读取场景中唯一的静态网格寻路器。
            pathfinder = FindFirstObjectByType<StaticGridPathfinder>();
        }

        // 没有静态寻路器时不进行直线穿墙移动。
        if (pathfinder == null)
        {
            // 结束本帧追击移动。
            return;
        }

        // 递减路径重算计时。
        meleeRepathRemaining -= elapsed;
        // 首次、路径用尽或时间到达时请求新的静态路径。
        if (meleePath == null || meleePathIndex >= meleePath.Count || meleeRepathRemaining <= 0f)
        {
            // 查询只考虑 Obstacle 的固定四向路径。
            meleePath = pathfinder.FindPath(transform.position, destination, GetDashColliderRadius());
            // 跳过当前起点单元，直接前往下一格。
            meleePathIndex = 1;
            // 重置下一次路径重算计时。
            meleeRepathRemaining = tuning.PathRepathInterval;
        }

        // 无可达路径时保持原位。
        if (meleePath == null || meleePathIndex >= meleePath.Count)
        {
            // 结束本帧追击移动。
            return;
        }

        // 跳过已经抵达的旧路径节点。
        while (meleePathIndex < meleePath.Count && ((Vector2)transform.position - meleePath[meleePathIndex]).sqrMagnitude <= 0.0001f)
        {
            // 前往下一个路径节点。
            meleePathIndex++;
        }

        // 路径节点全部完成时不再移动。
        if (meleePathIndex >= meleePath.Count)
        {
            // 结束本帧追击移动。
            return;
        }

        // 沿当前路径节点推进。
        transform.position = Vector2.MoveTowards(transform.position, meleePath[meleePathIndex], tuning.MoveSpeed * elapsed);
    }

    // 在未序列化场景玩家引用时按项目 Player 标签查找目标。
    private void ResolvePlayerTarget()
    {
        // 已经绑定有效玩家时不覆盖 Inspector 或运行时指定的目标。
        if (player != null)
        {
            // 保留当前玩家引用。
            return;
        }

        // 查找场景中带 Player 标签的玩家对象。
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        // 没有可用玩家时保留空引用并等待后续帧重试。
        if (playerObject == null)
        {
            // 结束本次目标解析。
            return;
        }

        // 绑定找到的场景玩家坐标。
        player = playerObject.transform;
    }

    // 根据现有行为字段返回只读开发信息状态。
    private EnemyDebugState GetDebugState()
    {
        // 缺少 Profile 时无法判断行为类型。
        if (profile == null)
        {
            // 报告未配置状态。
            return EnemyDebugState.Unconfigured;
        }

        // 普通远程仅区分前摇、冷却与待机。
        if (profile.EnemyType == EnemyType.Ranged)
        {
            // 前摇优先显示。
            if (windupElapsed > 0f)
            {
                // 报告远程前摇状态。
                return EnemyDebugState.RangedWindup;
            }

            // 冷却期间显示冷却状态。
            if (cooldownRemaining > 0f)
            {
                // 报告远程冷却状态。
                return EnemyDebugState.RangedCooldown;
            }

            // 报告远程待机状态。
            return EnemyDebugState.Idle;
        }

        // 冲刺阶段优先显示。
        if (meleeIsDashing)
        {
            // 报告近战冲刺状态。
            return EnemyDebugState.MeleeDashing;
        }

        // 近战前摇期间显示锁点状态。
        if (windupElapsed > 0f)
        {
            // 报告近战锁点前摇状态。
            return EnemyDebugState.MeleeDashWindup;
        }

        // 感应范围内且未进入冲刺距离时显示追击。
        if (player != null && ((Vector2)player.position - (Vector2)transform.position).sqrMagnitude <= ResolveDebugSensingRange() * ResolveDebugSensingRange())
        {
            // 报告近战追击状态。
            return EnemyDebugState.MeleeChasing;
        }

        // 前往最后感应位置时显示该状态。
        if (hasLastSensedPosition)
        {
            // 报告最后感应位置状态。
            return EnemyDebugState.MeleeLastKnown;
        }

        // 已建立游走目标时显示游走。
        if (hasWanderTarget)
        {
            // 报告近战游走状态。
            return EnemyDebugState.MeleeWandering;
        }

        // 报告近战待机状态。
        return EnemyDebugState.Idle;
    }

    // 解析 HUD 判断追击状态所需的感应距离。
    private float ResolveDebugSensingRange()
    {
        // 解析当前覆盖后的数值。
        EnemyTuning tuning = tuningOverride == null ? CreateProfileTuning(profile) : tuningOverride.Resolve(profile);
        // 返回当前生效的感应距离。
        return tuning.SensingRange;
    }

    // 按需要读取一次当前精灵的基础颜色。
    private void CacheBaseSpriteColor()
    {
        // 没有缓存时再读取同物体上的精灵渲染器。
        if (spriteRenderer == null)
        {
            // 获取可选的灰盒精灵渲染器。
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        // 已读取过或没有精灵时无需继续。
        if (hasBaseSpriteColor || spriteRenderer == null)
        {
            // 结束本次读取。
            return;
        }

        // 保存前摇外应显示的颜色。
        baseSpriteColor = spriteRenderer.color;
        // 标记基础颜色已准备完成。
        hasBaseSpriteColor = true;
    }

    // 用红色表示前摇，并在其他状态恢复基础颜色。
    private void SetWindupVisual(bool isWindingUp)
    {
        // 确保运行时添加的精灵也能被正确读取。
        CacheBaseSpriteColor();
        // 无可用精灵时跳过纯视觉反馈。
        if (!hasBaseSpriteColor || spriteRenderer == null)
        {
            // 结束本次视觉更新。
            return;
        }

        // 前摇显示红色，否则显示原始颜色。
        spriteRenderer.color = isWindingUp ? Color.red : baseSpriteColor;
    }

    // 将未挂载覆盖组件时的 Profile 转换为统一的只读数值。
    private static EnemyTuning CreateProfileTuning(EnemyProfile source)
    {
        // 返回 Profile 中的全部默认数值。
        return new EnemyTuning(
            source.MaxHealth,
            source.MoveSpeed,
            source.ContactDamage,
            source.SensingRange,
            source.PathRepathInterval,
            source.AttackWindupDuration,
            source.AttackCooldown,
            source.ProjectileSpeed,
            source.ProjectileDamage,
            source.DashDistance,
            source.DashSpeed,
            source.StunDuration);
    }
}
