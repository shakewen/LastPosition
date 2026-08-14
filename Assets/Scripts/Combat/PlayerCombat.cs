/*
 * 将攻击、闪避和恢复手牌转为玩家的实际战斗行为。
 */
// 引入委托类型，用于向显示层发布失败用牌通知。
using System;
using System.Collections.Generic;
using LastPosition.Application.Combat;
using LastPosition.Domain.Cards;
using LastPosition.Domain.Imprints;
using UnityEngine;

// 管理玩家手牌驱动的最小战斗行为。
public sealed class PlayerCombat : MonoBehaviour, IPlayerCardActionPort
{
    // 定义恢复牌的固定治疗数值。
    private const int HealAmount = 25;
    // 定义闪避牌的固定位移距离。
    private const float DodgeDistance = 3f;
    // 定义闪避停止在碰撞体前的安全边距。
    private const float DodgeCollisionPadding = 0.01f;

    // 缓存同一物体上的生命组件。
    private PlayerHealth playerHealth;
    // 缓存同一物体上的二维刚体组件。
    private Rigidbody2D playerRigidbody;
    // 缓存玩家自身碰撞体以判断是否需要碰撞预检。
    private Collider2D playerCollider;
    // 缓存同一对象上的攻击锁定器。
    private PlayerTargetLock targetLock;
    private PlayerImprintInteractor imprintInteractor;
    private PlayerImprintCollection imprintCollection;
    // 复用闪避碰撞检测结果以避免运行时分配。
    private readonly RaycastHit2D[] dodgeCastHits = new RaycastHit2D[1];
    // 保存本局战斗的手牌控制器。
    private HandController hand;
    private PlayerCardInputAdapter cardInputAdapter;
    private PlayerCombatFeatureController combatFeature;
    private string attackCardId;
    private string dodgeCardId;
    private string healCardId;
    private bool isChargingAttack;
    private float attackChargeStartedAt;
    private float pendingChargeDuration = -1f;
    // 保存本局最近一次有效的移动方向，未移动时默认角色朝下。
    private Vector2 lastMovementDirection = Vector2.down;
    // 配置攻击牌生成的玩家投射物模板。
    [Header("攻击投射物")]
    [SerializeField] private PlayerProjectile projectilePrefab;

    [Header("初始牌数")]
    [SerializeField, Min(0)] private int initialHandSize = 2;
    
    [Header("最大持有牌数")]
    [SerializeField, Min(1)] private int handLimit = 5;
    
    [Header("补牌间隔")]
    [SerializeField, Min(0.1f)] private float drawInterval = 2f;
    // 配置攻击牌的权重与数值来源资产。
    [Header("攻击牌配置")]
    [SerializeField] private CardDefinition attackCardDefinition;
    // 配置闪避牌的权重与数值来源资产。
    [Header("闪避牌配置")]
    [SerializeField] private CardDefinition dodgeCardDefinition;
    // 配置恢复牌的权重与数值来源资产。
    [Header("恢复牌配置")]
    [SerializeField] private CardDefinition healCardDefinition;

    [Header("输入迁移兼容")]
    [SerializeField] private bool useLegacyInput = true;

    // 提供当前手牌控制器的只读访问。
    public HandController Hand => hand;
    public float MoveSpeedMultiplier => isChargingAttack ? GetChargeMoveSpeedMultiplier() : 1f;
    public bool UsesLegacyInput => useLegacyInput;
    // 在一次玩家按键尝试没有生效时通知显示层。
    public event Action UseRejected;

    public void SetLegacyInputEnabled(bool enabled)
    {
        useLegacyInput = enabled;
    }

    // 初始化玩家生命引用和初始手牌。
    private void Awake()
    {
        // 获取同一物体上的生命组件。
        playerHealth = GetComponent<PlayerHealth>();
        // 获取同一物体上的二维刚体组件。
        playerRigidbody = GetComponent<Rigidbody2D>();
        // 获取玩家自身的二维碰撞体组件。
        playerCollider = GetComponent<Collider2D>();
        // 获取可选攻击锁定器。
        targetLock = GetComponent<PlayerTargetLock>();
        imprintInteractor = GetComponent<PlayerImprintInteractor>();
        imprintCollection = GetComponent<PlayerImprintCollection>();
        // 创建独立的手牌控制器。
        hand = new HandController();
        // 传入 Inspector 配置的节奏与三张基础牌权重。
        hand.Configure(initialHandSize, handLimit, drawInterval, new List<CardDefinition> { attackCardDefinition, dodgeCardDefinition, healCardDefinition }, null);
        // 发放本局初始手牌。
        hand.Reset();
        attackCardId = GetCardId(attackCardDefinition, BasicCardIds.Attack);
        dodgeCardId = GetCardId(dodgeCardDefinition, BasicCardIds.Dodge);
        healCardId = GetCardId(healCardDefinition, BasicCardIds.Heal);
        cardInputAdapter = new PlayerCardInputAdapter(attackCardId, dodgeCardId, healCardId);
        combatFeature = new PlayerCombatFeatureController(hand, this);
        combatFeature.Resolved += HandleCardUseResult;
    }

    // 推进运行时的自动补牌计时。
    private void Update()
    {
        // 在手牌控制器已初始化后推进补牌。
        if (hand != null)
        {
            // 使用当前帧间隔更新手牌状态。
            hand.Tick(Time.deltaTime);
        }

        if (!useLegacyInput)
        {
            return;
        }

        HandleLegacyInput();
    }

    private void HandleLegacyInput()
    {
        // 读取本帧 WASD 移动方向，用于更新最近有效的闪避朝向。
        Vector2 movementDirection = LegacyPlayerCombatInputReader.GetMovementDirection();

        bool chargeableAttack = HasChargeableAttack();
        if (LegacyPlayerCombatInputReader.IsAttackPressed() && chargeableAttack)
        {
            StartAttackCharge();
        }

        if (LegacyPlayerCombatInputReader.IsAttackReleased() && isChargingAttack)
        {
            HandleAttackReleased(LegacyPlayerCombatInputReader.GetAttackDirection(transform));
        }

        HandleCardInput(
            LegacyPlayerCombatInputReader.IsAttackPressed() && !chargeableAttack,
            LegacyPlayerCombatInputReader.IsDodgePressed(),
            LegacyPlayerCombatInputReader.IsHealPressed(),
            LegacyPlayerCombatInputReader.GetAttackDirection(transform),
            movementDirection);
    }

    public void HandleCardInput(
        bool attackPressed,
        bool dodgePressed,
        bool healPressed,
        Vector2 attackDirection,
        Vector2 movementDirection)
    {
        if (imprintInteractor != null && imprintInteractor.IsChoiceOpen)
        {
            return;
        }

        if (movementDirection.sqrMagnitude > Mathf.Epsilon)
        {
            lastMovementDirection = movementDirection.normalized;
        }

        IReadOnlyList<CardUseRequest> requests = cardInputAdapter.Collect(
            attackPressed,
            dodgePressed,
            healPressed,
            attackPressed ? ResolveAttackDirection(attackDirection) : Vector2.zero,
            movementDirection);
        for (int index = 0; index < requests.Count; index++)
        {
            combatFeature.Execute(requests[index]);
        }
    }

    public void HandleAttackReleased(Vector2 attackDirection)
    {
        if (!isChargingAttack)
        {
            return;
        }

        TryUseChargedAttack(ResolveAttackDirection(attackDirection), Time.time - attackChargeStartedAt);
    }

    // 只将失败尝试转换为显示通知，不改变手牌或战斗状态。
    public void HandleInputAttemptResult(bool wasUsed)
    {
        // 成功使用卡牌时不需要不可用反馈。
        if (wasUsed)
        {
            // 结束本次成功尝试处理。
            return;
        }

        // 通知已订阅的显示层播放不可用反馈。
        UseRejected?.Invoke();
    }

    private void HandleCardUseResult(CardUseResult result)
    {
        HandleInputAttemptResult(result.IsAccepted);
    }

    // 尝试消耗一张恢复牌并恢复生命。
    public bool TryUseHeal()
    {
        return ExecuteCard(healCardId, Vector2.zero);
    }

    // 尝试向指定方向执行闪避并消耗一张闪避牌。
    public bool TryUseDodge(Vector2 direction)
    {
        return ExecuteCard(dodgeCardId, direction);
    }

    private bool TryUseDodgeFromMovementInput(Vector2 movementDirection)
    {
        if (movementDirection.sqrMagnitude > Mathf.Epsilon)
        {
            lastMovementDirection = movementDirection.normalized;
        }

        return TryUseDodge(lastMovementDirection);
    }

    // 尝试向指定方向发射投射物并消耗一张攻击牌。
    public bool TryUseAttack(Vector2 direction)
    {
        return ExecuteCard(attackCardId, direction);
    }

    public bool TryUseChargedAttack(Vector2 direction, float chargeDuration)
    {
        if (!isChargingAttack && !HasChargeableAttack())
        {
            return TryUseAttack(direction);
        }

        isChargingAttack = false;
        pendingChargeDuration = Mathf.Max(0f, chargeDuration);
        try
        {
            return ExecuteCard(attackCardId, direction);
        }
        finally
        {
            pendingChargeDuration = -1f;
        }
    }

    public void BeginAttackCharge()
    {
        StartAttackCharge();
    }

    private void StartAttackCharge()
    {
        isChargingAttack = true;
        attackChargeStartedAt = Time.time;
    }

    public bool TryExecute(CardUseRequest request)
    {
        Vector2 direction = new Vector2(request.DirectionX, request.DirectionY);
        if (request.CardId == attackCardId)
        {
            return pendingChargeDuration >= 0f
                ? TryExecuteChargedAttack(direction, pendingChargeDuration)
                : TryExecuteAttack(direction);
        }

        if (request.CardId == dodgeCardId)
        {
            return TryExecuteDodge(direction);
        }

        return request.CardId == healCardId && TryExecuteHeal();
    }

    private bool TryExecuteHeal()
    {
        if (playerHealth == null)
        {
            return false;
        }

        if (playerHealth.IsFullHealth)
        {
            playerHealth.GrantOneHitShield();
            return true;
        }

        return playerHealth.TryRestoreHealth(Mathf.Max(0, Mathf.RoundToInt(healCardDefinition == null ? HealAmount : healCardDefinition.Value)));
    }

    private bool TryExecuteDodge(Vector2 direction)
    {
        if (playerHealth == null || playerRigidbody == null || direction.sqrMagnitude <= Mathf.Epsilon)
        {
            return false;
        }

        Vector2 dodgeDirection = direction.normalized;
        playerRigidbody.position += dodgeDirection * GetDodgeDistance(dodgeDirection);
        playerHealth.GrantDodgeInvulnerability();
        return true;
    }

    private bool TryExecuteAttack(Vector2 direction)
    {
        if (projectilePrefab == null || direction.sqrMagnitude <= Mathf.Epsilon)
        {
            return false;
        }

        CardEffectSnapshot effect = ResolveAttackEffect();
        bool hasMultiShot = HasTag(effect, "MultiShot");
        int shotCount = hasMultiShot ? Mathf.Max(1, Mathf.RoundToInt(effect.GetParameter("shotCount"))) : 1;
        float damageMultiplier = hasMultiShot ? Mathf.Max(0f, effect.GetParameter("damagePerShotMultiplier")) : 1f;
        int damage = Mathf.Max(0, Mathf.RoundToInt(effect.BaseValue * damageMultiplier));
        if (HasTag(effect, "AOE_FanSector"))
        {
            DealFanSectorDamage(direction, effect.GetParameter("angle"), effect.GetParameter("penetration"), damage);
            return true;
        }

        for (int index = 0; index < shotCount; index++)
        {
            PlayerProjectile projectile = Instantiate(projectilePrefab, transform.position, Quaternion.identity);
            projectile.Launch(direction, damage);
            if (HasTag(effect, "OnKillHeal"))
            {
                projectile.EnemyKilled += () => RestoreHealthFromAttackKill(effect.GetParameter("healRatio"));
            }
        }

        return true;
    }

    private bool TryExecuteChargedAttack(Vector2 direction, float chargeDuration)
    {
        if (projectilePrefab == null || direction.sqrMagnitude <= Mathf.Epsilon)
        {
            return false;
        }

        CardEffectSnapshot effect = ResolveAttackEffect();
        float minDuration = Mathf.Max(0f, effect.GetParameter("chargeMinDuration"));
        float maxDuration = Mathf.Max(minDuration, effect.GetParameter("chargeMaxDuration"));
        float normalizedCharge = maxDuration <= minDuration ? 1f : Mathf.Clamp01((chargeDuration - minDuration) / (maxDuration - minDuration));
        float multiplier = Mathf.Lerp(1f, Mathf.Max(0f, effect.GetParameter("chargedDamageMultiplier")), normalizedCharge);
        int damage = Mathf.Max(0, Mathf.RoundToInt(effect.BaseValue * multiplier));
        PlayerProjectile projectile = Instantiate(projectilePrefab, transform.position, Quaternion.identity);
        projectile.Launch(direction, damage);
        return true;
    }

    private bool ExecuteCard(string cardId, Vector2 direction)
    {
        return combatFeature != null && combatFeature.Execute(new CardUseRequest(cardId, direction.x, direction.y)).IsAccepted;
    }

    private void DealFanSectorDamage(Vector2 direction, float angle, float penetration, int damage)
    {
        Collider2D[] targets = Physics2D.OverlapCircleAll(transform.position, 5f);
        for (int index = 0; index < targets.Length; index++)
        {
            EnemyHealth target = targets[index].GetComponentInParent<EnemyHealth>();
            if (target == null)
            {
                continue;
            }

            Vector2 targetDirection = (Vector2)target.transform.position - (Vector2)transform.position;
            if (targetDirection.sqrMagnitude > Mathf.Epsilon && Vector2.Angle(direction, targetDirection) <= angle * 0.5f)
            {
                target.TryTakeDamage(damage);
            }
        }
    }

    private CardEffectSnapshot ResolveAttackEffect()
    {
        float baseDamage = attackCardDefinition == null ? projectilePrefab.Damage : attackCardDefinition.Value;
        ImprintCollection collection = imprintCollection == null ? new ImprintCollection() : imprintCollection.Collection;
        return new CardEffectResolver().Resolve(GetCardId(attackCardDefinition, BasicCardIds.Attack), baseDamage, collection);
    }

    public bool HasChargeableAttack()
    {
        return HasTag(ResolveAttackEffect(), "Chargeable");
    }

    private float GetChargeMoveSpeedMultiplier()
    {
        return Mathf.Max(0f, ResolveAttackEffect().GetParameter("chargeMoveSpeedMultiplier"));
    }

    private void RestoreHealthFromAttackKill(float ratio)
    {
        if (playerHealth != null)
        {
            playerHealth.TryRestoreHealth(Mathf.Max(0, Mathf.RoundToInt(playerHealth.MaxHealth * ratio)));
        }
    }

    private static bool HasTag(CardEffectSnapshot effect, string value)
    {
        for (int index = 0; index < effect.Tags.Count; index++)
        {
            if (effect.Tags[index].Value == value)
            {
                return true;
            }
        }

        return false;
    }

    private static string GetCardId(CardDefinition definition, string fallbackId)
    {
        return definition == null || string.IsNullOrWhiteSpace(definition.CardId) ? fallbackId : definition.CardId;
    }

    // 优先返回当前锁定目标方向，否则使用输入适配器提供的自由瞄准方向。
    private Vector2 ResolveAttackDirection(Vector2 fallbackDirection)
    {
        // 锁定器存在时读取其当前方向。
        if (targetLock != null)
        {
            // 刷新本帧最近目标。
            targetLock.RefreshTarget();
            // 读取锁定方向。
            Vector2 lockedDirection = targetLock.GetLockedDirection();
            // 存在锁定目标时优先攻击该方向。
            if (lockedDirection.sqrMagnitude > Mathf.Epsilon)
            {
                return lockedDirection;
            }
        }

        return fallbackDirection;
    }

    // 计算本次闪避可安全移动的距离。
    private float GetDodgeDistance(Vector2 dodgeDirection)
    {
        // 读取闪避牌配置的位移距离，缺少配置时保留原型默认值。
        float configuredDodgeDistance = dodgeCardDefinition == null ? DodgeDistance : Mathf.Max(0f, dodgeCardDefinition.Value);
        // 没有自身碰撞体时使用完整闪避距离。
        if (playerCollider == null)
        {
            // 返回完整闪避距离。
            return configuredDodgeDistance;
        }

        // 沿闪避方向检测即将碰撞的物体。
        int hitCount = playerRigidbody.Cast(dodgeDirection, dodgeCastHits, configuredDodgeDistance);
        // 没有碰撞物时使用完整闪避距离。
        if (hitCount == 0)
        {
            // 返回完整闪避距离。
            return configuredDodgeDistance;
        }

        // 停在第一个碰撞物前的安全位置。
        return Mathf.Max(0f, dodgeCastHits[0].distance - DodgeCollisionPadding);
    }
}
