/*
 * 定义敌人从当前位置到目标位置请求下一安全路点的可替换导航边界。
 */
using UnityEngine;

public interface IEnemyNavigation
{
    bool TryGetNextWaypoint(
        Vector2 currentPosition,
        Vector2 destination,
        float clearanceRadius,
        out Vector2 waypoint);
}
