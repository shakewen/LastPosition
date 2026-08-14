/*
 * 验证敌人弹体会在未命中时超时回收，并被下一次射击复用。
 */
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class EnemyProjectilePoolingTests
{
    [UnityTest]
    public IEnumerator Update_WhenProjectileDoesNotHit_ExpiresAndDeactivatesForReuse()
    {
        GameObject templateObject = new GameObject("EnemyProjectileLifetimeTemplateTest");
        GameObject projectileObject = null;
        try
        {
            Type projectileType = RequireType("EnemyProjectile");
            Type poolType = RequireType("EnemyProjectilePool");
            Component template = templateObject.AddComponent(projectileType);
            templateObject.SetActive(false);
            MethodInfo spawn = poolType.GetMethod("Spawn", BindingFlags.Static | BindingFlags.Public);
            Assert.That(spawn, Is.Not.Null);
            Component projectile = (Component)spawn.Invoke(null, new object[] { template, Vector3.zero, Quaternion.identity });
            projectileObject = projectile.gameObject;
            SetField(projectile, "maxLifetime", 0.05f);
            Invoke(projectile, "Launch", Vector2.right, 8f, 1);

            yield return new WaitForSeconds(0.1f);

            Assert.That(projectileObject.activeSelf, Is.False);
        }
        finally
        {
            if (projectileObject != null)
            {
                UnityEngine.Object.DestroyImmediate(projectileObject);
            }

            UnityEngine.Object.DestroyImmediate(templateObject);
        }
    }

    [Test]
    public void Spawn_AfterRecycle_ReusesSameProjectileInstance()
    {
        GameObject templateObject = new GameObject("EnemyProjectilePoolTemplateTest");
        GameObject spawnedObject = null;
        try
        {
            Type projectileType = RequireType("EnemyProjectile");
            Type poolType = RequireType("EnemyProjectilePool");
            Component template = templateObject.AddComponent(projectileType);
            MethodInfo spawn = poolType.GetMethod("Spawn", BindingFlags.Static | BindingFlags.Public);
            Assert.That(spawn, Is.Not.Null);
            MethodInfo recycle = projectileType.GetMethod("Recycle", BindingFlags.Instance | BindingFlags.Public);
            Assert.That(recycle, Is.Not.Null);

            Component first = (Component)spawn.Invoke(null, new object[] { template, Vector3.zero, Quaternion.identity });
            spawnedObject = first.gameObject;
            recycle.Invoke(first, null);
            Component second = (Component)spawn.Invoke(null, new object[] { template, Vector3.right, Quaternion.identity });

            Assert.That(second, Is.SameAs(first));
        }
        finally
        {
            if (spawnedObject != null)
            {
                UnityEngine.Object.DestroyImmediate(spawnedObject);
            }

            UnityEngine.Object.DestroyImmediate(templateObject);
        }
    }

    private static Type RequireType(string typeName)
    {
        Type type = Type.GetType($"{typeName}, LastPosition.Runtime");
        Assert.That(type, Is.Not.Null, $"缺少类型 {typeName}");
        return type;
    }

    private static void Invoke(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        method.Invoke(target, arguments);
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"缺少字段 {fieldName}");
        field.SetValue(target, value);
    }
}
