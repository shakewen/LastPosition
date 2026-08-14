/*
 * 验证敌人导航边界不依赖任一具体寻路实现，并只返回下一个导航路点。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class EnemyNavigationContractTests
{
    [Test]
    public void IEnemyNavigation_ExposesWaypointRequestWithoutConcretePathfinder()
    {
        Type navigationType = Type.GetType("IEnemyNavigation, LastPosition.Runtime");
        Assert.That(navigationType, Is.Not.Null);
        Assert.That(navigationType.IsInterface, Is.True);

        MethodInfo tryGetNextWaypoint = navigationType.GetMethod(
            "TryGetNextWaypoint",
            new[] { typeof(Vector2), typeof(Vector2), typeof(float), typeof(Vector2).MakeByRefType() });

        Assert.That(tryGetNextWaypoint, Is.Not.Null);
        Assert.That(tryGetNextWaypoint.ReturnType, Is.EqualTo(typeof(bool)));
    }
}
