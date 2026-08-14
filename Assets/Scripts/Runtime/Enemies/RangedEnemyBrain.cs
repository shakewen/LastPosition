/*
 * 根据视线和距离驱动远程敌人的追击、攻击、后退、沿墙与重新定位状态。
 */
using UnityEngine;

public enum RangedEnemyState
{
    Reposition,
    Chase,
    Attack,
    Strafe,
    Retreat,
    WallSlide,
    CornerResponse
}

public sealed class RangedEnemyBrain : MonoBehaviour
{
    [Header("敌人运行时配置")]
    [SerializeField] private EnemyRuntime runtime;
    [Header("远程风筝配置")]
    [SerializeField] private EnemyKitingProfile kiting;
    [Header("敌人刚体移动")]
    [SerializeField] private EnemyBodyMotor motor;
    [Header("敌人视线检测")]
    [SerializeField] private EnemyLineOfSight lineOfSight;
    [Header("敌人远程武器")]
    [SerializeField] private EnemyRangedWeapon weapon;

    private readonly EnemyYieldState yieldState = new EnemyYieldState();
    private Vector2 waypoint;
    private float repathRemaining;
    private float strafeRemaining;
    private float strafeCooldownRemaining;
    private float cornerBlockedElapsed;
    private float wallSideLockRemaining;
    private bool hasWaypoint;
    private bool isRetreating;
    private Vector2 wallSlideDirection;

    public RangedEnemyState State { get; private set; }
    public bool WeaponIsAllowedToAttack { get; private set; }

    private void FixedUpdate()
    {
        FixedTick(Time.fixedDeltaTime);
    }

    public void FixedTick(float deltaTime)
    {
        if (runtime == null || kiting == null || motor == null || runtime.Target == null)
        {
            SetMovement(Vector2.zero, deltaTime);
            SetWeapon(false, deltaTime, Vector2.zero);
            return;
        }

        Vector2 position = transform.position;
        Vector2 targetPosition = runtime.Target.position;
        Vector2 toTarget = targetPosition - position;
        float distance = toTarget.magnitude;
        bool hasLineOfSight = lineOfSight != null && lineOfSight.HasLineOfSight(position, targetPosition, kiting.LineOfSightMask);
        Vector2 desiredVelocity;
        bool mayAttack;

        if (!hasLineOfSight)
        {
            State = RangedEnemyState.Reposition;
            desiredVelocity = ResolvePathVelocity(position, targetPosition, 1f, deltaTime);
            mayAttack = false;
        }
        else if (ShouldRetreat(distance))
        {
            desiredVelocity = ResolveRetreatVelocity(position, targetPosition, deltaTime, out RangedEnemyState retreatState);
            State = retreatState;
            mayAttack = State == RangedEnemyState.CornerResponse;
        }
        else if (distance > kiting.AttackRange + kiting.RangeHysteresis)
        {
            State = RangedEnemyState.Chase;
            desiredVelocity = ResolvePathVelocity(position, targetPosition, 1f, deltaTime);
            mayAttack = false;
        }
        else
        {
            desiredVelocity = ResolveAttackVelocity(toTarget, deltaTime);
            mayAttack = true;
        }

        SetMovement(desiredVelocity, deltaTime);
        SetWeapon(mayAttack && hasLineOfSight, deltaTime, toTarget);
    }

    private bool ShouldRetreat(float distance)
    {
        if (isRetreating && distance >= kiting.RetreatExitDistance)
        {
            isRetreating = false;
        }
        else if (!isRetreating && distance < kiting.MinSafeDistance)
        {
            isRetreating = true;
        }

        return isRetreating;
    }

    private Vector2 ResolvePathVelocity(Vector2 position, Vector2 destination, float speedMultiplier, float deltaTime)
    {
        repathRemaining -= Mathf.Max(0f, deltaTime);
        if (runtime.Navigation == null)
        {
            return Vector2.zero;
        }

        if (!hasWaypoint || repathRemaining <= 0f || Vector2.Distance(position, waypoint) <= kiting.PathArrivalDistance)
        {
            if (!runtime.Navigation.TryGetNextWaypoint(position, destination, 0f, out waypoint))
            {
                hasWaypoint = false;
                return Vector2.zero;
            }

            hasWaypoint = true;
            repathRemaining = kiting.RepathInterval;
        }

        Vector2 direction = waypoint - position;
        return direction.sqrMagnitude <= Mathf.Epsilon ? Vector2.zero : direction.normalized * runtime.MoveSpeed * speedMultiplier;
    }

    private Vector2 ResolveRetreatVelocity(Vector2 position, Vector2 targetPosition, float deltaTime, out RangedEnemyState retreatState)
    {
        Vector2 away = position - targetPosition;
        Vector2 direction = away.sqrMagnitude <= Mathf.Epsilon ? Vector2.down : away.normalized;
        RaycastHit2D hit = Physics2D.CircleCast(position, kiting.RetreatProbeRadius, direction, kiting.RetreatProbeDistance, kiting.LineOfSightMask);
        if (hit.collider == null)
        {
            cornerBlockedElapsed = 0f;
            wallSideLockRemaining = 0f;
            retreatState = RangedEnemyState.Retreat;
            return direction * runtime.MoveSpeed * kiting.RetreatSpeedMult;
        }

        cornerBlockedElapsed = motor.ActualSpeed <= kiting.BlockedSpeedThreshold
            ? cornerBlockedElapsed + Mathf.Max(0f, deltaTime)
            : 0f;
        if (cornerBlockedElapsed >= kiting.CornerBlockedTimeout)
        {
            retreatState = RangedEnemyState.CornerResponse;
            return Vector2.zero;
        }

        wallSideLockRemaining -= Mathf.Max(0f, deltaTime);
        if (wallSideLockRemaining <= 0f)
        {
            wallSlideDirection = new Vector2(-hit.normal.y, hit.normal.x).normalized;
            wallSideLockRemaining = kiting.WallSideLockDuration;
        }

        Vector2 tangent = wallSlideDirection;
        if (tangent.sqrMagnitude <= Mathf.Epsilon)
        {
            retreatState = RangedEnemyState.CornerResponse;
            return Vector2.zero;
        }

        retreatState = RangedEnemyState.WallSlide;
        return tangent * runtime.MoveSpeed * kiting.WallSlideSpeedMult;
    }

    private Vector2 ResolveAttackVelocity(Vector2 toTarget, float deltaTime)
    {
        strafeCooldownRemaining = Mathf.Max(0f, strafeCooldownRemaining - Mathf.Max(0f, deltaTime));
        if (strafeRemaining > 0f)
        {
            strafeRemaining = Mathf.Max(0f, strafeRemaining - Mathf.Max(0f, deltaTime));
            State = RangedEnemyState.Strafe;
            Vector2 side = new Vector2(-toTarget.y, toTarget.x).normalized;
            return side * runtime.MoveSpeed * kiting.StrafeSpeedMult;
        }

        if (strafeCooldownRemaining <= 0f && kiting.StrafeDuration > 0f)
        {
            strafeRemaining = kiting.StrafeDuration;
            strafeCooldownRemaining = kiting.StrafeCooldown;
        }

        State = RangedEnemyState.Attack;
        return Vector2.zero;
    }

    private void SetMovement(Vector2 desiredVelocity, float deltaTime)
    {
        EnemyYieldSettings settings = new EnemyYieldSettings(kiting == null ? 0f : kiting.StuckTimeout, kiting == null ? 0f : kiting.BlockedSpeedThreshold, kiting == null ? 0f : kiting.YieldDuration, kiting == null ? 0f : kiting.YieldRetryInterval);
        if (motor == null || yieldState.Tick(desiredVelocity.sqrMagnitude > Mathf.Epsilon, motor == null ? 0f : motor.ActualSpeed, deltaTime, settings))
        {
            motor?.Stop();
            return;
        }

        motor.SetDesiredVelocity(desiredVelocity);
    }

    private void SetWeapon(bool permitted, float deltaTime, Vector2 direction)
    {
        WeaponIsAllowedToAttack = permitted;
        if (weapon == null)
        {
            return;
        }

        weapon.SetAttackPermission(permitted);
        weapon.Tick(deltaTime, transform.position, direction, runtime);
    }
}
