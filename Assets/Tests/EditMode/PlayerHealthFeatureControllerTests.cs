/*
 * 验证玩家生命 Application Feature 的伤害、无敌与一次性护盾结算。
 */
using System;
using System.Reflection;
using NUnit.Framework;

public sealed class PlayerHealthFeatureControllerTests
{
    [Test]
    public void TryTakeDamage_WhenShieldIsActive_AbsorbsDamageWithoutStartingHitInvulnerability()
    {
        Type controllerType = Type.GetType("LastPosition.Application.Combat.PlayerHealthFeatureController, LastPosition.Application");

        Assert.That(controllerType, Is.Not.Null);

        object controller = Activator.CreateInstance(controllerType, 100);
        Invoke(controller, "GrantOneHitShield", 0f, 5f);

        Assert.That(Invoke(controller, "TryTakeDamage", 20, 1f, 1f), Is.False);
        Assert.That(ReadProperty<int>(controller, "CurrentHealth"), Is.EqualTo(100));
        Assert.That(Invoke(controller, "IsHitInvulnerable", 1f), Is.False);
        Assert.That(Invoke(controller, "HasOneHitShield", 1f), Is.False);
    }

    private static object Invoke(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        return method.Invoke(target, arguments);
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return (T)property.GetValue(target);
    }
}
