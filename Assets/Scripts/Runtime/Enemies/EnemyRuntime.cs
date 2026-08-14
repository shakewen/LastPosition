/*
 * 聚合敌人基础数值、局部覆盖、目标与正式导航引用，供行为组件读取。
 */
using UnityEngine;

public sealed class EnemyRuntime : MonoBehaviour
{
    [Header("敌人基础配置")]
    [SerializeField] private EnemyProfile profile;
    [Header("单体数值覆盖")]
    [SerializeField] private EnemyTuningOverride tuningOverride;
    [Header("玩家目标")]
    [SerializeField] private Transform player;
    [Header("正式静态导航")]
    [SerializeField] private StaticAStarNavigation navigation;

    public int ResolveMaxHealth => ResolveTuning().MaxHealth;
    public float MoveSpeed => ResolveTuning().MoveSpeed;
    public int ContactDamage => ResolveTuning().ContactDamage;
    public float PathRepathInterval => ResolveTuning().PathRepathInterval;
    public float AttackWindupDuration => ResolveTuning().AttackWindupDuration;
    public float AttackCooldown => ResolveTuning().AttackCooldown;
    public float ProjectileSpeed => ResolveTuning().ProjectileSpeed;
    public int ProjectileDamage => ResolveTuning().ProjectileDamage;
    public Transform Target => player;
    public StaticAStarNavigation Navigation => navigation;

    public void Configure(Transform configuredTarget, StaticAStarNavigation configuredNavigation)
    {
        player = configuredTarget;
        navigation = configuredNavigation;
    }

    private EnemyTuning ResolveTuning()
    {
        if (profile == null)
        {
            return default(EnemyTuning);
        }

        if (tuningOverride != null)
        {
            return tuningOverride.Resolve(profile);
        }

        return new EnemyTuning(
            profile.MaxHealth,
            profile.MoveSpeed,
            profile.ContactDamage,
            profile.SensingRange,
            profile.PathRepathInterval,
            profile.AttackWindupDuration,
            profile.AttackCooldown,
            profile.ProjectileSpeed,
            profile.ProjectileDamage,
            profile.DashDistance,
            profile.DashSpeed,
            profile.StunDuration);
    }
}
