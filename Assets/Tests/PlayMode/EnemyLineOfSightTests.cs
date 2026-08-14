/*
 * 验证正式视线组件仅依赖配置的静态阻挡掩码。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class EnemyLineOfSightTests
{
    [Test]
    public void HasLineOfSight_WhenConfiguredMaskHasNoCollider_ReturnsTrue()
    {
        Type lineOfSightType = Type.GetType("EnemyLineOfSight, LastPosition.Runtime");
        Assert.That(lineOfSightType, Is.Not.Null);

        GameObject enemyObject = new GameObject("Enemy");
        try
        {
            Component lineOfSight = enemyObject.AddComponent(lineOfSightType);
            MethodInfo hasLineOfSight = lineOfSightType.GetMethod("HasLineOfSight");
            Assert.That(hasLineOfSight, Is.Not.Null);

            bool visible = (bool)hasLineOfSight.Invoke(lineOfSight, new object[] { Vector2.zero, Vector2.right, (LayerMask)0 });

            Assert.That(visible, Is.True);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(enemyObject);
        }
    }
}
