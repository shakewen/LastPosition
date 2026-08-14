/*
 * 统一识别正式墙体、正式实体掩体和旧灰盒路障对投射物的阻挡语义。
 */
using UnityEngine;

public static class ProjectileBlocker
{
    public static bool IsBlocked(Collider2D collider)
    {
        return collider != null
            && (collider.GetComponentInParent<NavigationObstacle>() != null
                || collider.GetComponentInParent<SolidCover>() != null
                || collider.GetComponentInParent<Obstacle>() != null);
    }
}
