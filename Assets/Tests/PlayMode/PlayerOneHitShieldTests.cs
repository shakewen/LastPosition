/*
 * 验证满血恢复牌授予的一次性护盾会消耗手牌并抵消下一次伤害。
 */
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class PlayerOneHitShieldTests
{
    [Test]
    public void TryUseHeal_WhenFullHealth_ConsumesCardAndGrantsShield()
    {
        GameObject player = new GameObject("FullHealthHealShieldTest");
        PlayerHealth health = PlayerHealthTestFactory.AddConfigured(player);
        PlayerCombat combat = player.AddComponent<PlayerCombat>();
        SetCards(combat.Hand, CardType.Heal);

        Assert.That(combat.TryUseHeal(), Is.True);
        Assert.That(combat.Hand.Count, Is.EqualTo(0));
        Assert.That(ReadProperty<bool>(health, "HasOneHitShield"), Is.True);

        Object.DestroyImmediate(player);
    }

    [Test]
    public void TryTakeDamage_WithOneHitShield_ConsumesShieldWithoutLosingHealth()
    {
        GameObject player = new GameObject("OneHitShieldDamageTest");
        PlayerHealth health = PlayerHealthTestFactory.AddConfigured(player);
        Invoke(health, "GrantOneHitShield");

        Assert.That(health.TryTakeDamage(10), Is.False);
        Assert.That(health.CurrentHealth, Is.EqualTo(health.MaxHealth));
        Assert.That(ReadProperty<bool>(health, "HasOneHitShield"), Is.False);
        Assert.That(health.TryTakeDamage(10), Is.True);
        Assert.That(health.CurrentHealth, Is.EqualTo(health.MaxHealth - 10));

        Object.DestroyImmediate(player);
    }

    private static void SetCards(HandController hand, params CardType[] cardTypes)
    {
        hand.Restore(cardTypes);
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return (T)property.GetValue(target);
    }

    private static void Invoke(object target, string methodName)
    {
        MethodInfo method = target.GetType().GetMethod(methodName);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        method.Invoke(target, null);
    }
}
