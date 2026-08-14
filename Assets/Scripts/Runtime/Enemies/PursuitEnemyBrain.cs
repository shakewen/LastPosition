/*
 * 让基础近战敌人沿正式静态 A* 路径追击已注入的玩家目标。
 */
using UnityEngine;

public sealed class PursuitEnemyBrain : MonoBehaviour
{
    [Header("敌人运行时配置")]
    [SerializeField] private EnemyRuntime runtime;
    [Header("敌人刚体移动")]
    [SerializeField] private EnemyBodyMotor motor;

    private Vector2 waypoint;
    private float repathRemaining;
    private bool hasWaypoint;

    private void FixedUpdate()
    {
        FixedTick(Time.fixedDeltaTime);
    }

    public void FixedTick(float deltaTime)
    {
        if (runtime == null || motor == null || runtime.Target == null || runtime.Navigation == null)
        {
            Stop();
            return;
        }

        repathRemaining -= Mathf.Max(0f, deltaTime);
        Vector2 position = transform.position;
        if (!hasWaypoint || repathRemaining <= 0f || Vector2.Distance(position, waypoint) <= 0.01f)
        {
            if (!runtime.Navigation.TryGetNextWaypoint(position, runtime.Target.position, 0f, out waypoint))
            {
                Stop();
                return;
            }

            hasWaypoint = true;
            repathRemaining = runtime.PathRepathInterval;
        }

        Vector2 direction = waypoint - position;
        motor.SetDesiredVelocity(direction.sqrMagnitude <= Mathf.Epsilon ? Vector2.zero : direction.normalized * runtime.MoveSpeed);
    }

    private void Stop()
    {
        hasWaypoint = false;
        if (motor != null)
        {
            motor.Stop();
        }
    }
}
