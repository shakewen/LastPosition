/*
 * 验证正式与灰盒掩体标记都会被统一的弹体阻挡规则识别。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class FormalProjectileCoverTests
{
    [TestCase("SolidCover")]
    [TestCase("NavigationObstacle")]
    [TestCase("Obstacle")]
    public void IsBlocked_WhenColliderHasSupportedCoverMarker_ReturnsTrue(string markerTypeName)
    {
        Type blockerType = Type.GetType("ProjectileBlocker, LastPosition.Runtime");
        Type markerType = Type.GetType(markerTypeName + ", LastPosition.Runtime");
        Assert.That(blockerType, Is.Not.Null);
        Assert.That(markerType, Is.Not.Null);

        GameObject coverObject = new GameObject(markerTypeName);
        try
        {
            BoxCollider2D collider = coverObject.AddComponent<BoxCollider2D>();
            coverObject.AddComponent(markerType);
            MethodInfo isBlocked = blockerType.GetMethod("IsBlocked", BindingFlags.Public | BindingFlags.Static);
            Assert.That(isBlocked, Is.Not.Null);

            bool blocked = (bool)isBlocked.Invoke(null, new object[] { collider });

            Assert.That(blocked, Is.True);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(coverObject);
        }
    }

    [TestCase("PlayerProjectile")]
    [TestCase("EnemyProjectile")]
    public void HandleImpact_WhenColliderHasNavigationObstacle_ReturnsTrue(string projectileTypeName)
    {
        Type projectileType = Type.GetType(projectileTypeName + ", LastPosition.Runtime");
        Type obstacleType = Type.GetType("NavigationObstacle, LastPosition.Runtime");
        Assert.That(projectileType, Is.Not.Null);
        Assert.That(obstacleType, Is.Not.Null);

        GameObject projectileObject = new GameObject(projectileTypeName);
        GameObject wallObject = new GameObject("FormalWall");
        try
        {
            Component projectile = projectileObject.AddComponent(projectileType);
            Collider2D wall = wallObject.AddComponent<BoxCollider2D>();
            wallObject.AddComponent(obstacleType);
            MethodInfo handleImpact = projectileType.GetMethod("HandleImpact", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(handleImpact, Is.Not.Null);

            bool impacted = (bool)handleImpact.Invoke(projectile, new object[] { wall });

            Assert.That(impacted, Is.True);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(wallObject);
            UnityEngine.Object.DestroyImmediate(projectileObject);
        }
    }
}
