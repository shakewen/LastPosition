/*
 * 验证同批地面印记只能选择一项，未选项仍能回到后续候选池。
 */
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

public sealed class ImprintChoiceSessionTests
{
    [Test]
    public void TrySelect_GrantsOnlySelectedOptionAndResolvesTheWholeChoice()
    {
        object collection = ImprintTestFactory.CreateCollection();
        object fanSector = ImprintTestFactory.CreateDefinition(
            "fan-sector", "attack", "CombatReward", 1f, grantedTags: new[] { "AOE_FanSector" });
        object multiShot = ImprintTestFactory.CreateDefinition(
            "multi-shot", "attack", "CombatReward", 1f, grantedTags: new[] { "MultiShot" });
        object session = CreateSession(collection, fanSector, multiShot);

        Assert.That(ReadDefinitionIds(session, "Options"), Is.EquivalentTo(new[] { "fan-sector", "multi-shot" }));
        Assert.That(CallBool(session, "TrySelect", "fan-sector"), Is.True);
        Assert.That(ReadProperty<bool>(session, "IsResolved"), Is.True);
        Assert.That(ReadProperty<string>(ReadProperty<object>(session, "SelectedDefinition"), "ImprintId"), Is.EqualTo("fan-sector"));
        Assert.That(ImprintTestFactory.ReadImprintIds(ReadProperty<object>(collection, "Definitions")), Is.EqualTo(new[] { "fan-sector" }));
        Assert.That(CallBool(session, "TrySelect", "multi-shot"), Is.False);
    }

    [Test]
    public void TrySelect_LeavesTheUnselectedOptionEligibleForLaterRewards()
    {
        object collection = ImprintTestFactory.CreateCollection();
        object fanSector = ImprintTestFactory.CreateDefinition(
            "fan-sector", "attack", "CombatReward", 1f, grantedTags: new[] { "AOE_FanSector" });
        object multiShot = ImprintTestFactory.CreateDefinition(
            "multi-shot", "attack", "CombatReward", 1f, grantedTags: new[] { "MultiShot" });
        object session = CreateSession(collection, fanSector, multiShot);

        Assert.That(CallBool(session, "TrySelect", "fan-sector"), Is.True);

        object candidates = ImprintTestFactory.Call(
            ImprintTestFactory.CreateSelector(),
            "SelectCandidates",
            ImprintTestFactory.CreateRewardSource("CombatReward"),
            ImprintTestFactory.CreateDefinitions(fanSector, multiShot),
            collection);

        Assert.That(ImprintTestFactory.ReadImprintIds(candidates), Is.EqualTo(new[] { "multi-shot" }));
    }

    private static object CreateSession(object collection, params object[] options)
    {
        Type type = Type.GetType("LastPosition.Domain.Imprints.ImprintChoiceSession, LastPosition.Domain");
        Assert.That(type, Is.Not.Null, "缺少领域类型 Imprints.ImprintChoiceSession");
        return Activator.CreateInstance(type, collection, ImprintTestFactory.CreateDefinitions(options));
    }

    private static bool CallBool(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        return (bool)method.Invoke(target, arguments);
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return (T)property.GetValue(target);
    }

    private static List<string> ReadDefinitionIds(object values, string propertyName)
    {
        var result = new List<string>();
        foreach (object definition in (IEnumerable)ReadProperty<object>(values, propertyName))
        {
            result.Add(ReadProperty<string>(definition, "ImprintId"));
        }

        return result;
    }
}
