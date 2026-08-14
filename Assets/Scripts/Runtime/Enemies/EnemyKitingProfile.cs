/*
 * 保存远程风筝敌人的全部可调距离、视线、横移、沿墙和让行参数。
 */
using UnityEngine;

[CreateAssetMenu(menuName = "LastPosition/Enemies/Enemy Kiting Profile", fileName = "EnemyKitingProfile")]
public sealed class EnemyKitingProfile : ScriptableObject
{
    [Header("最佳攻击距离")]
    [SerializeField, Min(0.1f)] private float attackRange = 8f;
    [Header("后退进入距离")]
    [SerializeField, Min(0f)] private float minSafeDistance = 3.5f;
    [Header("后退退出距离")]
    [SerializeField, Min(0f)] private float retreatExitDistance = 4.2f;
    [Header("攻击距离滞后")]
    [SerializeField, Min(0f)] private float rangeHysteresis = 0.25f;
    [Header("后退速度倍率")]
    [SerializeField, Min(0f)] private float retreatSpeedMult = 0.8f;
    [Header("路径重选间隔")]
    [SerializeField, Min(0.01f)] private float repathInterval = 0.25f;
    [Header("目标移动重选阈值")]
    [SerializeField, Min(0f)] private float targetMoveThreshold = 0.5f;
    [Header("路径到点距离")]
    [SerializeField, Min(0.01f)] private float pathArrivalDistance = 0.1f;
    [Header("视线阻挡层")]
    [SerializeField] private LayerMask lineOfSightMask;
    [Header("视线检查间隔")]
    [SerializeField, Min(0.01f)] private float lineOfSightCheckInterval = 0.1f;
    [Header("横移速度倍率")]
    [SerializeField, Min(0f)] private float strafeSpeedMult = 0.55f;
    [Header("横移持续时间")]
    [SerializeField, Min(0f)] private float strafeDuration = 0.4f;
    [Header("横移冷却")]
    [SerializeField, Min(0f)] private float strafeCooldown = 0.8f;
    [Header("后退探测半径")]
    [SerializeField, Min(0f)] private float retreatProbeRadius = 0.25f;
    [Header("后退探测距离")]
    [SerializeField, Min(0f)] private float retreatProbeDistance = 0.8f;
    [Header("沿墙速度倍率")]
    [SerializeField, Min(0f)] private float wallSlideSpeedMult = 0.7f;
    [Header("沿墙侧向锁定")]
    [SerializeField, Min(0f)] private float wallSideLockDuration = 0.35f;
    [Header("角落受阻超时")]
    [SerializeField, Min(0f)] private float cornerBlockedTimeout = 0.5f;
    [Header("堵塞判定时间")]
    [SerializeField, Min(0f)] private float stuckTimeout = 0.6f;
    [Header("堵塞速度阈值")]
    [SerializeField, Min(0f)] private float blockedSpeedThreshold = 0.05f;
    [Header("让行持续时间")]
    [SerializeField, Min(0f)] private float yieldDuration = 0.2f;
    [Header("让行重试间隔")]
    [SerializeField, Min(0f)] private float yieldRetryInterval = 0.25f;

    public float AttackRange => attackRange;
    public float MinSafeDistance => minSafeDistance;
    public float RetreatExitDistance => retreatExitDistance;
    public float RangeHysteresis => rangeHysteresis;
    public float RetreatSpeedMult => retreatSpeedMult;
    public float RepathInterval => repathInterval;
    public float TargetMoveThreshold => targetMoveThreshold;
    public float PathArrivalDistance => pathArrivalDistance;
    public LayerMask LineOfSightMask => lineOfSightMask;
    public float LineOfSightCheckInterval => lineOfSightCheckInterval;
    public float StrafeSpeedMult => strafeSpeedMult;
    public float StrafeDuration => strafeDuration;
    public float StrafeCooldown => strafeCooldown;
    public float RetreatProbeRadius => retreatProbeRadius;
    public float RetreatProbeDistance => retreatProbeDistance;
    public float WallSlideSpeedMult => wallSlideSpeedMult;
    public float WallSideLockDuration => wallSideLockDuration;
    public float CornerBlockedTimeout => cornerBlockedTimeout;
    public float StuckTimeout => stuckTimeout;
    public float BlockedSpeedThreshold => blockedSpeedThreshold;
    public float YieldDuration => yieldDuration;
    public float YieldRetryInterval => yieldRetryInterval;

    private void Reset()
    {
        lineOfSightMask = LayerMask.GetMask("NavigationObstacle", "SolidCover");
    }
}
