/*
 * 验证纯生命状态只处理数值变化和死亡边界，不处理 Unity 时间或表现。
 */
using System;
using System.Reflection;
using NUnit.Framework;

public sealed class HealthStateTests
{
    [Test]
    public void DamageAndRestore_ClampsHealthWithinConfiguredRange()
    {
        object health = CreateHealthState(100);

        Assert.That(Invoke(health, "TryApplyDamage", 30), Is.EqualTo(true));
        Assert.That(ReadProperty(health, "Current"), Is.EqualTo(70));
        Assert.That(Invoke(health, "TryRestore", 50), Is.EqualTo(true));
        Assert.That(ReadProperty(health, "Current"), Is.EqualTo(100));
        Assert.That(Invoke(health, "TryRestore", 1), Is.EqualTo(false));
    }

    [Test]
    public void Damage_WhenHealthReachesZero_RejectsFurtherRestore()
    {
        object health = CreateHealthState(10);

        Assert.That(Invoke(health, "TryApplyDamage", 10), Is.EqualTo(true));
        Assert.That(ReadProperty(health, "IsDead"), Is.EqualTo(true));
        Assert.That(Invoke(health, "TryRestore", 1), Is.EqualTo(false));
    }

    private static object CreateHealthState(int maxHealth)
    {
        Type healthStateType = Type.GetType("LastPosition.Domain.Combat.HealthState, LastPosition.Domain");
        Assert.That(healthStateType, Is.Not.Null);
        return Activator.CreateInstance(healthStateType, maxHealth);
    }

    private static object Invoke(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        return method.Invoke(target, arguments);
    }

    private static object ReadProperty(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return property.GetValue(target);
    }
}
