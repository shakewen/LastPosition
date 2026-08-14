/*
 * 验证印记将基础卡牌面板解析为独立且可读取的最终效果快照。
 */
using System.Collections;
using System.Reflection;
using NUnit.Framework;

public sealed class CardEffectResolverTests
{
    [Test]
    public void Resolve_WithoutImprints_PreservesBasePanel()
    {
        object resolver = ImprintTestFactory.CreateResolver();
        object collection = ImprintTestFactory.CreateCollection();

        object effect = ImprintTestFactory.Call(resolver, "Resolve", "attack", 10f, collection);

        Assert.That(ReadFloat(effect, "BaseValue"), Is.EqualTo(10f));
        Assert.That(ReadFloat(effect, "FinalValue"), Is.EqualTo(10f));
        Assert.That(ReadStringValues(effect, "Tags"), Is.Empty);
        Assert.That(ReadFloat(effect, "GetParameter", "shotCount"), Is.EqualTo(0f));
    }

    [Test]
    public void Resolve_CompatibleCardImprints_MergesTagsAndParameters()
    {
        object collection = ImprintTestFactory.CreateCollection();
        object multiShot = ImprintTestFactory.CreateDefinition(
            "multi-shot",
            "attack",
            "CombatReward",
            1f,
            grantedTags: new[] { "MultiShot" },
            parameterKeys: new[] { "shotCount", "damagePerShot" },
            parameterValues: new[] { 3f, -0.3f });
        object fanSector = ImprintTestFactory.CreateDefinition(
            "fan-sector",
            "attack",
            "CombatReward",
            1f,
            grantedTags: new[] { "AOE_FanSector" },
            parameterKeys: new[] { "angle", "penetration" },
            parameterValues: new[] { 45f, 99f });
        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", multiShot), Is.True);
        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", fanSector), Is.True);

        object effect = ImprintTestFactory.Call(ImprintTestFactory.CreateResolver(), "Resolve", "attack", 10f, collection);

        Assert.That(ReadFloat(effect, "FinalValue"), Is.EqualTo(10f));
        Assert.That(ReadStringValues(effect, "Tags"), Is.EquivalentTo(new[] { "MultiShot", "AOE_FanSector" }));
        Assert.That(ReadFloat(effect, "GetParameter", "shotCount"), Is.EqualTo(3f));
        Assert.That(ReadFloat(effect, "GetParameter", "angle"), Is.EqualTo(45f));
        Assert.That(ReadFloat(effect, "GetParameter", "penetration"), Is.EqualTo(99f));
    }

    [Test]
    public void Resolve_OtherCardImprints_DoesNotChangeRequestedCard()
    {
        object collection = ImprintTestFactory.CreateCollection();
        object healBuff = ImprintTestFactory.CreateDefinition(
            "next-attack-buff",
            "heal",
            "CombatReward",
            1f,
            grantedTags: new[] { "NextAttackBuff" },
            parameterKeys: new[] { "damageBonus" },
            parameterValues: new[] { 1.5f });
        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", healBuff), Is.True);

        object effect = ImprintTestFactory.Call(ImprintTestFactory.CreateResolver(), "Resolve", "attack", 10f, collection);

        Assert.That(ReadFloat(effect, "FinalValue"), Is.EqualTo(10f));
        Assert.That(ReadStringValues(effect, "Tags"), Is.Empty);
        Assert.That(ReadFloat(effect, "GetParameter", "damageBonus"), Is.EqualTo(0f));
    }

    private static float ReadFloat(object target, string propertyName, params object[] arguments)
    {
        if (arguments.Length == 0)
        {
            PropertyInfo property = target.GetType().GetProperty(propertyName);
            Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
            return (float)property.GetValue(target);
        }

        MethodInfo method = target.GetType().GetMethod(propertyName);
        Assert.That(method, Is.Not.Null, $"缺少方法 {propertyName}");
        return (float)method.Invoke(target, arguments);
    }

    private static string[] ReadStringValues(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        Assert.That(property.GetValue(target), Is.InstanceOf<IEnumerable>());
        var values = new System.Collections.Generic.List<string>();
        foreach (object tag in (IEnumerable)property.GetValue(target))
        {
            PropertyInfo value = tag.GetType().GetProperty("Value");
            Assert.That(value, Is.Not.Null, "Tag 缺少 Value 属性");
            values.Add((string)value.GetValue(tag));
        }

        return values.ToArray();
    }
}
