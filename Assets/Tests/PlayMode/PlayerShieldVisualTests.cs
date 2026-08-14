/*
 * 验证一次性护盾出现、闪烁与消失时的玩家视觉反馈。
 */
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class PlayerShieldVisualTests
{
    [Test]
    public void Update_WhenOneHitShieldGranted_ShowsWhiteShieldAndHidesItAfterAbsorbingDamage()
    {
        GameObject player = new GameObject("PlayerShieldVisualTest");
        PlayerHealth health = PlayerHealthTestFactory.AddConfigured(player);
        Type visualType = Type.GetType("PlayerShieldVisual, LastPosition.Runtime");
        Assert.That(visualType, Is.Not.Null);

        Component visual = player.AddComponent(visualType);
        Invoke(health, "GrantOneHitShield");
        Invoke(visual, "Update");

        Assert.That(ReadProperty<bool>(visual, "IsVisible"), Is.True);
        LineRenderer shieldRenderer = player.GetComponent<LineRenderer>();
        Assert.That(shieldRenderer, Is.Not.Null);
        Assert.That(shieldRenderer.startColor, Is.EqualTo(Color.white));

        health.TryTakeDamage(10);
        Invoke(visual, "Update");

        Assert.That(ReadProperty<bool>(visual, "IsVisible"), Is.False);
        UnityEngine.Object.DestroyImmediate(player);
    }

    [UnityTest]
    public IEnumerator Update_WhenOneHitShieldNearExpiry_StartsBlinkingAndHidesAfterExpiry()
    {
        GameObject player = new GameObject("PlayerShieldBlinkTest");
        try
        {
            PlayerHealth health = PlayerHealthTestFactory.AddConfigured(player);
            SetField(health, "oneHitShieldDuration", 0.1f);
            Type visualType = Type.GetType("PlayerShieldVisual, LastPosition.Runtime");
            Assert.That(visualType, Is.Not.Null);

            Component visual = player.AddComponent(visualType);
            Invoke(health, "GrantOneHitShield");
            Invoke(visual, "Update");

            Assert.That(ReadProperty<bool>(visual, "IsBlinking"), Is.True);
            yield return new WaitForSeconds(0.15f);
            Invoke(visual, "Update");
            Assert.That(ReadProperty<bool>(visual, "IsVisible"), Is.False);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(player);
        }
    }

    private static void Invoke(object target, string methodName)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        method.Invoke(target, null);
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return (T)property.GetValue(target);
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"缺少字段 {fieldName}");
        field.SetValue(target, value);
    }
}
