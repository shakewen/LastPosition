/*
 * 验证 PlayerHealth 只适配 Unity 时间、事件与表现，并显式接收生命 Feature。
 */
using System.Reflection;
using LastPosition.Application.Combat;
using NUnit.Framework;
using UnityEngine;

public sealed class PlayerHealthRuntimeAdapterTests
{
    [Test]
    public void Configure_UsesInjectedFeatureAsTheOnlyHealthStateOwner()
    {
        GameObject player = new GameObject("PlayerHealthRuntimeAdapterTest");
        try
        {
            PlayerHealth health = player.AddComponent<PlayerHealth>();
            FieldInfo featureField = typeof(PlayerHealth).GetField("feature", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo configure = typeof(PlayerHealth).GetMethod("Configure");
            PropertyInfo isConfigured = typeof(PlayerHealth).GetProperty("IsConfigured");

            Assert.That(featureField, Is.Not.Null);
            Assert.That(featureField.FieldType, Is.EqualTo(typeof(PlayerHealthFeatureController)));
            Assert.That(typeof(PlayerHealth).GetField("healthState", BindingFlags.Instance | BindingFlags.NonPublic), Is.Null);
            Assert.That(configure, Is.Not.Null);
            Assert.That(isConfigured, Is.Not.Null);

            configure.Invoke(health, new object[] { new PlayerHealthFeatureController(100) });

            Assert.That((bool)isConfigured.GetValue(health), Is.True);
            Assert.That(health.TryTakeDamage(10), Is.True);
            Assert.That(health.CurrentHealth, Is.EqualTo(90));
        }
        finally
        {
            Object.DestroyImmediate(player);
        }
    }
}
