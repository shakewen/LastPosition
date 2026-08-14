// 引入委托类型，用于通知玩家死亡。
/*
 * 管理玩家生命、受伤无敌、闪避无敌与死亡通知。
 */
using System;
using LastPosition.Domain.Combat;
// 引入 Unity 基础组件类型。
using UnityEngine;

// 管理玩家生命、真实受击无敌和闪避无敌。
public sealed class PlayerHealth : MonoBehaviour
{
    // 配置玩家最大生命。
    [Header("最大生命")]
    [SerializeField] private int maxHealth = 100;
    // 配置真实受伤后的无敌时长。
    [Header("受伤无敌时长")]
    [SerializeField] private float hitInvulnerabilityDuration = 1f;
    // 配置闪避时的独立无敌时长。
    [Header("闪避无敌时长")]
    [SerializeField] private float dodgeInvulnerabilityDuration = 0.2f;
    [Header("一次性护盾持续时间")]
    [SerializeField, Min(0.1f)] private float oneHitShieldDuration = 5f;
    [Header("受伤闪烁间隔")]
    [SerializeField, Min(0.05f)] private float hitFlashInterval = 0.1f;
    [Header("受伤闪烁透明度")]
    [SerializeField, Range(0f, 1f)] private float hitFlashAlpha = 0.25f;

    // 保存当前生命。
    private HealthState healthState;
    // 保存真实受伤无敌结束时间。
    private float hitInvulnerabilityEndTime;
    // 保存闪避无敌结束时间。
    private float dodgeInvulnerabilityEndTime;
    // 保存最后一次有效伤害。
    private int lastDamageAmount;
    // 防止死亡事件重复触发。
    private bool isDead;
    // 缓存同物体上的玩家模型。
    private PlayerModel playerModel;
    private OneHitShieldState oneHitShield;
    private SpriteRenderer[] hitFlashRenderers;
    private Color[] hitFlashBaseColors;
    private Coroutine hitFlashCoroutine;

    // 提供最大生命只读访问。
    public int MaxHealth => maxHealth;
    // 提供当前生命只读访问。
    public int CurrentHealth => healthState == null ? maxHealth : healthState.Current;
    // 提供最后一次有效伤害只读访问。
    public int LastDamageAmount => lastDamageAmount;
    // 提供真实受伤无敌结束时间。
    public float HitInvulnerabilityEndTime => hitInvulnerabilityEndTime;
    // 判断真实受伤无敌是否仍在生效。
    public bool IsHitInvulnerable => Time.time < hitInvulnerabilityEndTime;
    // 判断闪避无敌是否仍在生效。
    public bool IsDodgeInvulnerable => Time.time < dodgeInvulnerabilityEndTime;
    public bool IsFullHealth => !isDead && healthState != null && healthState.IsFull;
    public bool HasOneHitShield => oneHitShield != null && oneHitShield.IsActive(Time.time);
    public float OneHitShieldRemainingTime => oneHitShield == null ? 0f : oneHitShield.GetRemainingTime(Time.time);
    public bool IsHitFlashing => hitFlashCoroutine != null;
    // 在生命归零时通知外部组件。
    public event Action Died;

    // 初始化有效的生命上限与当前生命。
    private void Awake()
    {
        // 获取玩家存活状态模型。
        playerModel = GetComponent<PlayerModel>();
        // 避免 Inspector 填入无效生命上限。
        maxHealth = Mathf.Max(1, maxHealth);
        oneHitShieldDuration = Mathf.Max(0.1f, oneHitShieldDuration);
        hitFlashInterval = Mathf.Max(0.05f, hitFlashInterval);
        hitFlashAlpha = Mathf.Clamp01(hitFlashAlpha);
        // 新建或重载场景时恢复满血。
        healthState = new HealthState(maxHealth);
        oneHitShield = new OneHitShieldState();
        CacheHitFlashRenderers();
    }

    // 尝试施加一次真实生命伤害，并返回是否实际扣血。
    public bool TryTakeDamage(int damage)
    {
        // 非正伤害不属于有效伤害。
        if (damage <= 0)
        {
            // 拒绝无效伤害。
            return false;
        }

        // 死亡、受伤无敌或闪避无敌期间均不再扣血。
        if (isDead || IsHitInvulnerable || IsDodgeInvulnerable)
        {
            // 保持已有无敌结束时间不变。
            return false;
        }

        // 扣除生命且不低于零。
        if (oneHitShield != null && oneHitShield.TryAbsorb(Time.time))
        {
            return false;
        }

        if (healthState == null || !healthState.TryApplyDamage(damage))
        {
            return false;
        }
        // 记录本次真实伤害。
        lastDamageAmount = damage;
        // 仅真实扣血开启受伤无敌。
        hitInvulnerabilityEndTime = Time.time + hitInvulnerabilityDuration;
        StartHitFlash();

        // 生命归零时只触发一次死亡事件。
        if (healthState.IsDead)
        {
            // 标记死亡以阻止重复通知。
            isDead = true;
            // 同步玩家模型的死亡状态。
            playerModel?.MarkDead();
            // 通知订阅者玩家已死亡。
            Died?.Invoke();
        }

        // 报告本次伤害有效。
        return true;
    }

    // 尝试恢复生命，并返回是否实际恢复了生命。
    public bool TryRestoreHealth(int amount)
    {
        // 拒绝无效恢复、死亡状态与满血状态。
        if (healthState == null || isDead)
        {
            // 保持当前生命不变。
            return false;
        }

        // 恢复生命但不超过生命上限。
        return healthState.TryRestore(amount);
    }

    // 授予独立的短暂闪避无敌。
    public void GrantDodgeInvulnerability()
    {
        // 使用当前时间独立计算闪避无敌结束点。
        dodgeInvulnerabilityEndTime = Time.time + dodgeInvulnerabilityDuration;
    }

    public void GrantOneHitShield()
    {
        oneHitShield?.Grant(Time.time, oneHitShieldDuration);
    }

    private void OnDisable()
    {
        StopHitFlash();
    }

    private void CacheHitFlashRenderers()
    {
        hitFlashRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        hitFlashBaseColors = new Color[hitFlashRenderers.Length];
        for (int index = 0; index < hitFlashRenderers.Length; index++)
        {
            hitFlashBaseColors[index] = hitFlashRenderers[index].color;
        }
    }

    private void StartHitFlash()
    {
        StopHitFlash();
        if (hitFlashRenderers == null)
        {
            CacheHitFlashRenderers();
        }

        hitFlashCoroutine = StartCoroutine(PlayHitFlash());
    }

    private System.Collections.IEnumerator PlayHitFlash()
    {
        bool dimmed = true;
        WaitForSeconds interval = new WaitForSeconds(hitFlashInterval);
        while (IsHitInvulnerable)
        {
            SetHitFlashAlpha(dimmed ? hitFlashAlpha : 1f);
            dimmed = !dimmed;
            yield return interval;
        }

        RestoreHitFlashColors();
        hitFlashCoroutine = null;
    }

    private void StopHitFlash()
    {
        if (hitFlashCoroutine != null)
        {
            StopCoroutine(hitFlashCoroutine);
            hitFlashCoroutine = null;
        }

        RestoreHitFlashColors();
    }

    private void SetHitFlashAlpha(float alphaMultiplier)
    {
        for (int index = 0; index < hitFlashRenderers.Length; index++)
        {
            Color color = hitFlashBaseColors[index];
            color.a *= alphaMultiplier;
            hitFlashRenderers[index].color = color;
        }
    }

    private void RestoreHitFlashColors()
    {
        if (hitFlashRenderers == null || hitFlashBaseColors == null)
        {
            return;
        }

        for (int index = 0; index < hitFlashRenderers.Length; index++)
        {
            if (hitFlashRenderers[index] != null)
            {
                hitFlashRenderers[index].color = hitFlashBaseColors[index];
            }
        }
    }
}
