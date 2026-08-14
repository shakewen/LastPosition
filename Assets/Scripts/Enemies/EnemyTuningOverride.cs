/*
 * 按字段选择性覆盖 EnemyProfile 默认值，避免复制整份敌人配置。
 */
using System;
using UnityEngine;

// 保存解析完成后供敌人行为读取的只读数值。
public readonly struct EnemyTuning
{
    // 使用所有解析后的字段创建只读调参结果。
    public EnemyTuning(int maxHealth, float moveSpeed, int contactDamage, float sensingRange, float pathRepathInterval, float attackWindupDuration, float attackCooldown, float projectileSpeed, int projectileDamage, float dashDistance, float dashSpeed, float stunDuration)
    {
        // 保存最大生命值。
        MaxHealth = maxHealth;
        // 保存移动速度。
        MoveSpeed = moveSpeed;
        // 保存接触伤害。
        ContactDamage = contactDamage;
        // 保存感应距离。
        SensingRange = sensingRange;
        // 保存路径重选间隔。
        PathRepathInterval = pathRepathInterval;
        // 保存攻击前摇。
        AttackWindupDuration = attackWindupDuration;
        // 保存攻击冷却。
        AttackCooldown = attackCooldown;
        // 保存敌人弹速。
        ProjectileSpeed = projectileSpeed;
        // 保存远程弹体伤害。
        ProjectileDamage = projectileDamage;
        // 保存冲刺距离。
        DashDistance = dashDistance;
        // 保存冲刺速度。
        DashSpeed = dashSpeed;
        // 保存冲刺硬直时间。
        StunDuration = stunDuration;
    }

    // 提供最大生命值。
    public int MaxHealth { get; }
    // 提供移动速度。
    public float MoveSpeed { get; }
    // 提供接触伤害。
    public int ContactDamage { get; }
    // 提供感应距离。
    public float SensingRange { get; }
    // 提供路径重选间隔。
    public float PathRepathInterval { get; }
    // 提供攻击前摇。
    public float AttackWindupDuration { get; }
    // 提供攻击冷却。
    public float AttackCooldown { get; }
    // 提供敌人弹速。
    public float ProjectileSpeed { get; }
    // 提供远程弹体伤害。
    public int ProjectileDamage { get; }
    // 提供冲刺距离。
    public float DashDistance { get; }
    // 提供冲刺速度。
    public float DashSpeed { get; }
    // 提供冲刺硬直时间。
    public float StunDuration { get; }
}

// 为单个敌人或 Prefab Variant 提供字段级数值覆盖。
public sealed class EnemyTuningOverride : MonoBehaviour
{
    // 配置是否覆盖最大生命值。
    [Header("覆盖最大生命开关")]
    [SerializeField] private bool useMaxHealthOverride;
    // 配置最大生命值覆盖值。
    [Header("覆盖最大生命值")]
    [SerializeField, Min(1)] private int maxHealthOverride = 30;
    // 配置是否覆盖移动速度。
    [Header("覆盖移动速度开关")]
    [SerializeField] private bool useMoveSpeedOverride;
    // 配置移动速度覆盖值。
    [Header("覆盖移动速度")]
    [SerializeField, Min(0f)] private float moveSpeedOverride = 2f;
    // 配置是否覆盖接触伤害。
    [Header("覆盖接触伤害开关")]
    [SerializeField] private bool useContactDamageOverride;
    // 配置接触伤害覆盖值。
    [Header("覆盖接触伤害")]
    [SerializeField, Min(0)] private int contactDamageOverride = 10;
    // 配置是否覆盖感应距离。
    [Header("覆盖感应距离开关")]
    [SerializeField] private bool useSensingRangeOverride;
    // 配置感应距离覆盖值。
    [Header("覆盖感应距离")]
    [SerializeField, Min(0f)] private float sensingRangeOverride = 8f;
    // 配置是否覆盖路径重选间隔。
    [Header("覆盖路径重选间隔开关")]
    [SerializeField] private bool usePathRepathIntervalOverride;
    // 配置路径重选间隔覆盖值。
    [Header("覆盖路径重选间隔")]
    [SerializeField, Min(0.01f)] private float pathRepathIntervalOverride = 0.5f;
    // 配置是否覆盖攻击前摇。
    [Header("覆盖攻击前摇开关")]
    [SerializeField] private bool useAttackWindupDurationOverride;
    // 配置攻击前摇覆盖值。
    [Header("覆盖攻击前摇")]
    [SerializeField, Min(0f)] private float attackWindupDurationOverride = 0.5f;
    // 配置是否覆盖攻击冷却。
    [Header("覆盖攻击冷却开关")]
    [SerializeField] private bool useAttackCooldownOverride;
    // 配置攻击冷却覆盖值。
    [Header("覆盖攻击冷却")]
    [SerializeField, Min(0.01f)] private float attackCooldownOverride = 1.5f;
    // 配置是否覆盖敌人弹速。
    [Header("覆盖敌人弹速开关")]
    [SerializeField] private bool useProjectileSpeedOverride;
    // 配置敌人弹速覆盖值。
    [Header("覆盖敌人弹速")]
    [SerializeField, Min(0f)] private float projectileSpeedOverride = 8f;
    // 配置是否覆盖远程弹体伤害。
    [Header("覆盖远程弹体伤害开关")]
    [SerializeField] private bool useProjectileDamageOverride;
    // 配置远程弹体伤害覆盖值。
    [Header("覆盖远程弹体伤害")]
    [SerializeField, Min(0)] private int projectileDamageOverride = 10;
    // 配置是否覆盖冲刺距离。
    [Header("覆盖冲刺距离开关")]
    [SerializeField] private bool useDashDistanceOverride;
    // 配置冲刺距离覆盖值。
    [Header("覆盖冲刺距离")]
    [SerializeField, Min(0f)] private float dashDistanceOverride = 5f;
    // 配置是否覆盖冲刺速度。
    [Header("覆盖冲刺速度开关")]
    [SerializeField] private bool useDashSpeedOverride;
    // 配置冲刺速度覆盖值。
    [Header("覆盖冲刺速度")]
    [SerializeField, Min(0f)] private float dashSpeedOverride = 12f;
    // 配置是否覆盖冲刺硬直时间。
    [Header("覆盖冲刺硬直时间开关")]
    [SerializeField] private bool useStunDurationOverride;
    // 配置冲刺硬直时间覆盖值。
    [Header("覆盖冲刺硬直时间")]
    [SerializeField, Min(0f)] private float stunDurationOverride = 0.5f;

    // 从默认 Profile 与已启用覆盖值解析最终调参。
    public EnemyTuning Resolve(EnemyProfile profile)
    {
        // 拒绝缺失的默认配置。
        if (profile == null)
        {
            // 报告调用方配置错误。
            throw new ArgumentNullException(nameof(profile));
        }

        // 返回每个字段独立解析后的最终数值。
        return new EnemyTuning(
            useMaxHealthOverride ? maxHealthOverride : profile.MaxHealth,
            useMoveSpeedOverride ? moveSpeedOverride : profile.MoveSpeed,
            useContactDamageOverride ? contactDamageOverride : profile.ContactDamage,
            useSensingRangeOverride ? sensingRangeOverride : profile.SensingRange,
            usePathRepathIntervalOverride ? pathRepathIntervalOverride : profile.PathRepathInterval,
            useAttackWindupDurationOverride ? attackWindupDurationOverride : profile.AttackWindupDuration,
            useAttackCooldownOverride ? attackCooldownOverride : profile.AttackCooldown,
            useProjectileSpeedOverride ? projectileSpeedOverride : profile.ProjectileSpeed,
            useProjectileDamageOverride ? projectileDamageOverride : profile.ProjectileDamage,
            useDashDistanceOverride ? dashDistanceOverride : profile.DashDistance,
            useDashSpeedOverride ? dashSpeedOverride : profile.DashSpeed,
            useStunDurationOverride ? stunDurationOverride : profile.StunDuration);
    }
}
