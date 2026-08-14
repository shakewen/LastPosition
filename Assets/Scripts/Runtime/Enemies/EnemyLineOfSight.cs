/*
 * 使用远程敌人配置的正式静态掩码判断两点之间是否存在有效视线。
 */
using UnityEngine;

public sealed class EnemyLineOfSight : MonoBehaviour
{
    public bool HasLineOfSight(Vector2 origin, Vector2 destination, LayerMask obstacleMask)
    {
        return Physics2D.Linecast(origin, destination, obstacleMask).collider == null;
    }
}
