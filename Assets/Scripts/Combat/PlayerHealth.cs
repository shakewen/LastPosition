/*
 * 适配玩家生命 Feature 的 Unity 时间、死亡通知与受击闪烁表现。
 */
using System;
using LastPosition.Application.Combat;
using UnityEngine;

public sealed class PlayerHealth : MonoBehaviour
{
    [Header("最大生命")]
    [SerializeField] private int maxHealth = 100;
    [Header("受伤无敌时长")]
    [SerializeField] private float hitInvulnerabilityDuration = 1f;
    [Header("闪避无敌时长")]
    [SerializeField] private float dodgeInvulnerabilityDuration = 0.2f;
    [Header("一次性护盾持续时间")]
    [SerializeField, Min(0.1f)] private float oneHitShieldDuration = 5f;
    [Header("受伤闪烁间隔")]
    [SerializeField, Min(0.05f)] private float hitFlashInterval = 0.1f;
    [Header("受伤闪烁透明度")]
    [SerializeField, Range(0f, 1f)] private float hitFlashAlpha = 0.25f;

    private PlayerHealthFeatureController feature;
    private PlayerModel playerModel;
    private SpriteRenderer[] hitFlashRenderers;
    private Color[] hitFlashBaseColors;
    private Coroutine hitFlashCoroutine;

    public int MaxHealthConfiguration => Mathf.Max(1, maxHealth);
    public bool IsConfigured => feature != null;
    public int MaxHealth => feature == null ? MaxHealthConfiguration : feature.MaxHealth;
    public int CurrentHealth => feature == null ? MaxHealthConfiguration : feature.CurrentHealth;
    public int LastDamageAmount => feature == null ? 0 : feature.LastDamageAmount;
    public float HitInvulnerabilityEndTime => feature == null ? float.NegativeInfinity : feature.HitInvulnerabilityEndTime;
    public bool IsHitInvulnerable => feature != null && feature.IsHitInvulnerable(Time.time);
    public bool IsDodgeInvulnerable => feature != null && feature.IsDodgeInvulnerable(Time.time);
    public bool IsFullHealth => feature != null && feature.IsFullHealth;
    public bool HasOneHitShield => feature != null && feature.HasOneHitShield(Time.time);
    public float OneHitShieldRemainingTime => feature == null ? 0f : feature.GetOneHitShieldRemainingTime(Time.time);
    public bool IsHitFlashing => hitFlashCoroutine != null;

    public event Action Died;

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);
        oneHitShieldDuration = Mathf.Max(0.1f, oneHitShieldDuration);
        hitFlashInterval = Mathf.Max(0.05f, hitFlashInterval);
        hitFlashAlpha = Mathf.Clamp01(hitFlashAlpha);
        playerModel = GetComponent<PlayerModel>();
        CacheHitFlashRenderers();
    }

    public void Configure(PlayerHealthFeatureController configuredFeature)
    {
        feature = configuredFeature ?? throw new ArgumentNullException(nameof(configuredFeature));
    }

    public bool TryTakeDamage(int damage)
    {
        if (feature == null || !feature.TryTakeDamage(damage, Time.time, hitInvulnerabilityDuration))
        {
            return false;
        }

        StartHitFlash();
        if (feature.IsDead)
        {
            playerModel?.MarkDead();
            Died?.Invoke();
        }

        return true;
    }

    public bool TryRestoreHealth(int amount)
    {
        return feature != null && feature.TryRestoreHealth(amount);
    }

    public void GrantDodgeInvulnerability()
    {
        feature?.GrantDodgeInvulnerability(Time.time, dodgeInvulnerabilityDuration);
    }

    public void GrantOneHitShield()
    {
        feature?.GrantOneHitShield(Time.time, oneHitShieldDuration);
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
