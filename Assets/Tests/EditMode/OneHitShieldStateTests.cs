/*
 * 验证一次性护盾的持续时间与单次伤害抵消规则。
 */
using System;
using System.Reflection;
using NUnit.Framework;

public sealed class OneHitShieldStateTests
{
    [Test]
    public void Grant_ExpiresAtConfiguredDuration()
    {
        object shield = CreateShield();

        Invoke(shield, "Grant", 10f, 5f);

        Assert.That(Invoke(shield, "IsActive", 14.99f), Is.True);
        Assert.That(Invoke(shield, "IsActive", 15f), Is.False);
    }

    [Test]
    public void TryAbsorb_ConsumesOnlyOneIncomingDamage()
    {
        object shield = CreateShield();

        Invoke(shield, "Grant", 10f, 5f);

        Assert.That(Invoke(shield, "TryAbsorb", 12f), Is.True);
        Assert.That(Invoke(shield, "TryAbsorb", 12f), Is.False);
    }

    private static object CreateShield()
    {
        Type shieldType = Type.GetType("LastPosition.Domain.Combat.OneHitShieldState, LastPosition.Domain");
        Assert.That(shieldType, Is.Not.Null);
        return Activator.CreateInstance(shieldType);
    }

    private static object Invoke(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        return method.Invoke(target, arguments);
    }
}
