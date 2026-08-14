/*
 * 验证远程敌人的可调行为配置与运行时依赖注入契约。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class EnemyKitingProfileTests
{
    [TestCase("attackRange", 8f)]
    [TestCase("minSafeDistance", 3.5f)]
    [TestCase("retreatExitDistance", 4.2f)]
    [TestCase("repathInterval", 0.25f)]
    [TestCase("yieldDuration", 0.2f)]
    public void SerializedFields_ExposeExpectedFirstPlaytestDefaults(string fieldName, float expectedValue)
    {
        Type profileType = Type.GetType("EnemyKitingProfile, LastPosition.Runtime");
        Assert.That(profileType, Is.Not.Null);

        ScriptableObject profile = ScriptableObject.CreateInstance(profileType);
        try
        {
            FieldInfo field = profileType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null);
            Assert.That(field.GetCustomAttribute<SerializeField>(), Is.Not.Null);
            Assert.That((float)field.GetValue(profile), Is.EqualTo(expectedValue));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(profile);
        }
    }

    [Test]
    public void Configure_StoresTheWaveInjectedTargetAndNavigation()
    {
        Type runtimeType = Type.GetType("EnemyRuntime, LastPosition.Runtime");
        Assert.That(runtimeType, Is.Not.Null);

        GameObject enemyObject = new GameObject("Enemy");
        GameObject playerObject = new GameObject("Player");
        GameObject navigationObject = new GameObject("Navigation");
        try
        {
            Component runtime = enemyObject.AddComponent(runtimeType);
            StaticAStarNavigation navigation = navigationObject.AddComponent<StaticAStarNavigation>();
            MethodInfo configure = runtimeType.GetMethod("Configure");
            Assert.That(configure, Is.Not.Null);

            configure.Invoke(runtime, new object[] { playerObject.transform, navigation });

            Assert.That(runtimeType.GetProperty("Target").GetValue(runtime), Is.EqualTo(playerObject.transform));
            Assert.That(runtimeType.GetProperty("Navigation").GetValue(runtime), Is.EqualTo(navigation));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(navigationObject);
            UnityEngine.Object.DestroyImmediate(playerObject);
            UnityEngine.Object.DestroyImmediate(enemyObject);
        }
    }
}
