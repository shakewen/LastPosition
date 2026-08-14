/*
 * 验证输入适配器和执行器只负责请求转换与结果转发，不直接持有玩家组件或 HUD。
 */
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class PlayerCardBoundaryTests
{
    [Test]
    public void Collect_PreservesInputOrderAndDirections()
    {
        Type adapterType = Type.GetType("PlayerCardInputAdapter, LastPosition.Runtime");
        Assert.That(adapterType, Is.Not.Null);
        object adapter = Activator.CreateInstance(adapterType);

        IList requests = (IList)Invoke(adapter, "Collect", true, true, true, new Vector2(2f, 1f), new Vector2(-1f, 3f));

        Assert.That(requests.Count, Is.EqualTo(3));
        AssertRequest(requests[0], "attack", 2f, 1f);
        AssertRequest(requests[1], "dodge", -1f, 3f);
        AssertRequest(requests[2], "heal", 0f, 0f);
    }

    [Test]
    public void RuntimeAssembly_HasNoDeprecatedPlayerCardExecutor()
    {
        Type executorType = Type.GetType("PlayerCardExecutor, LastPosition.Runtime");
        Assert.That(executorType, Is.Null);
    }

    [Test]
    public void ConfiguredCardIds_ArePreservedByInputAdapter()
    {
        Type adapterType = Type.GetType("PlayerCardInputAdapter, LastPosition.Runtime");
        Assert.That(adapterType, Is.Not.Null);
        object adapter = Activator.CreateInstance(adapterType, "shot", "roll", "repair");
        IList requests = (IList)Invoke(adapter, "Collect", true, false, false, Vector2.right, Vector2.zero);

        Assert.That(ReadProperty(requests[0], "CardId"), Is.EqualTo("shot"));
    }

    [Test]
    public void PlayerCombatInputAdapter_ExposesExplicitCombatAndCameraReferences()
    {
        Type adapterType = Type.GetType("PlayerCombatInputAdapter, LastPosition.Runtime");

        Assert.That(adapterType, Is.Not.Null);
        AssertSerializedField(adapterType, "playerCombat", typeof(PlayerCombat));
        AssertSerializedField(adapterType, "aimCamera", typeof(Camera));
        AssertSerializedField(adapterType, "externalInputEnabled", typeof(bool));
    }

    [Test]
    public void PlayerCombat_HasNoLegacyInputFallback()
    {
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        Type legacyReaderType = Type.GetType("LegacyPlayerCombatInputReader, LastPosition.Runtime");

        Assert.That(playerCombatType, Is.Not.Null);
        Assert.That(legacyReaderType, Is.Null);
        Assert.That(playerCombatType.GetField("useLegacyInput", BindingFlags.Instance | BindingFlags.NonPublic), Is.Null);
        Assert.That(playerCombatType.GetMethod("SetLegacyInputEnabled"), Is.Null);
    }

    private static void AssertRequest(object request, string cardId, float directionX, float directionY)
    {
        Assert.That(ReadProperty(request, "CardId"), Is.EqualTo(cardId));
        Assert.That(ReadProperty(request, "DirectionX"), Is.EqualTo(directionX));
        Assert.That(ReadProperty(request, "DirectionY"), Is.EqualTo(directionY));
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

    private static void AssertSerializedField(Type type, string fieldName, Type fieldType)
    {
        FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"缺少字段 {fieldName}");
        Assert.That(field.FieldType, Is.EqualTo(fieldType));
        Assert.That(field.GetCustomAttribute<SerializeField>(), Is.Not.Null);
    }
}
