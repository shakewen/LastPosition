/*
 * 验证正式敌人的唯一刚体移动入口会建立稳定的二维物理配置。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class EnemyPhysicsContractTests
{
    [Test]
    public void Awake_ConfiguresEnemyBodyAsDynamicInterpolatedAndNoGravity()
    {
        Type motorType = Type.GetType("EnemyBodyMotor, LastPosition.Runtime");
        Assert.That(motorType, Is.Not.Null);

        GameObject enemyObject = new GameObject("EnemyBody");
        try
        {
            Rigidbody2D body = enemyObject.AddComponent<Rigidbody2D>();
            enemyObject.AddComponent(motorType);

            Assert.That(body.bodyType, Is.EqualTo(RigidbodyType2D.Dynamic));
            Assert.That(body.gravityScale, Is.Zero);
            Assert.That(body.interpolation, Is.EqualTo(RigidbodyInterpolation2D.Interpolate));
            Assert.That(body.freezeRotation, Is.True);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(enemyObject);
        }
    }
}
