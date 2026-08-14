/*
 * 保存一类敌人的默认数值，供 Prefab、Variant 与场景实例共同读取。
 */
using UnityEngine;

// 声明测试房支持的三种敌人类型。
public enum EnemyType
{
    // 普通远程敌人。
    Ranged,
    // 普通近战敌人。
    Melee,
    // 冲撞精英敌人。
    ChargeElite
}

// 保存敌人默认调参值的 ScriptableObject。
[CreateAssetMenu(menuName = "LastPosition/Enemies/Enemy Profile", fileName = "EnemyProfile")]
public sealed class EnemyProfile : ScriptableObject
{
    // 配置该 Profile 对应的敌人行为类型。
    [Header("敌人类型")]
    [SerializeField] private EnemyType enemyType = EnemyType.Ranged;
    // 配置敌人的最大生命值。
    [Header("最大生命")]
    [SerializeField, Min(1)] private int maxHealth = 30;
    // 配置敌人的基础移动速度。
    [Header("移动速度")]
    [SerializeField, Min(0f)] private float moveSpeed = 2f;
    // 配置敌人接触玩家时的伤害。
    [Header("接触伤害")]
    [SerializeField, Min(0)] private int contactDamage = 10;
    // 配置敌人开始感应玩家的半径。
    [Header("感应距离")]
    [SerializeField, Min(0f)] private float sensingRange = 8f;
    // 配置敌人重新请求静态路径的时间间隔。
    [Header("路径重选间隔")]
    [SerializeField, Min(0.01f)] private float pathRepathInterval = 0.5f;
    // 配置远程敌人发射前的可读前摇时间。
    [Header("攻击前摇")]
    [SerializeField, Min(0f)] private float attackWindupDuration = 0.5f;
    // 配置远程敌人两次攻击之间的冷却时间。
    [Header("攻击冷却")]
    [SerializeField, Min(0.01f)] private float attackCooldown = 1.5f;
    // 配置远程敌人弹体的飞行速度。
    [Header("敌人弹速")]
    [SerializeField, Min(0f)] private float projectileSpeed = 8f;
    // 配置远程敌人弹体命中玩家时的独立伤害。
    [Header("远程弹体伤害")]
    [SerializeField, Min(0)] private int projectileDamage = 10;
    // 配置冲刺的最大移动距离。
    [Header("冲刺距离")]
    [SerializeField, Min(0f)] private float dashDistance = 5f;
    // 配置冲刺期间的移动速度。
    [Header("冲刺速度")]
    [SerializeField, Min(0f)] private float dashSpeed = 12f;
    // 配置冲刺结束后不可行动的硬直时间。
    [Header("冲刺后硬直")]
    [SerializeField, Min(0f)] private float stunDuration = 0.5f;

    // 提供敌人类型的只读访问。
    public EnemyType EnemyType => enemyType;
    // 提供最大生命值的只读访问。
    public int MaxHealth => maxHealth;
    // 提供移动速度的只读访问。
    public float MoveSpeed => moveSpeed;
    // 提供接触伤害的只读访问。
    public int ContactDamage => contactDamage;
    // 提供感应距离的只读访问。
    public float SensingRange => sensingRange;
    // 提供路径重选间隔的只读访问。
    public float PathRepathInterval => pathRepathInterval;
    // 提供攻击前摇的只读访问。
    public float AttackWindupDuration => attackWindupDuration;
    // 提供攻击冷却的只读访问。
    public float AttackCooldown => attackCooldown;
    // 提供敌人弹速的只读访问。
    public float ProjectileSpeed => projectileSpeed;
    // 提供远程弹体伤害的只读访问。
    public int ProjectileDamage => projectileDamage;
    // 提供冲刺距离的只读访问。
    public float DashDistance => dashDistance;
    // 提供冲刺速度的只读访问。
    public float DashSpeed => dashSpeed;
    // 提供硬直时长的只读访问。
    public float StunDuration => stunDuration;
}
