/*
 * 验证印记二选一灰盒面板会显示共享会话，并仅结算玩家确认的选项。
 */
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class ImprintChoiceHUDTests
{
    private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

    [TearDown]
    public void TearDown()
    {
        for (int index = createdObjects.Count - 1; index >= 0; index--)
        {
            if (createdObjects[index] != null)
            {
                UnityEngine.Object.DestroyImmediate(createdObjects[index]);
            }
        }
    }

    [Test]
    public void TryInteractNearby_OpensHudAndConfirmsTheSelectedOption()
    {
        GameObject playerObject = CreateObject("ImprintChoiceHUDTest_Player");
        Component playerImprints = playerObject.AddComponent<PlayerImprintCollection>();
        Component interactor = playerObject.AddComponent(RequireType("PlayerImprintInteractor", "LastPosition.Runtime"));
        Component hud = CreateHud(interactor);
        Component drop = CreateDrop(CreateAsset("AttackFanSector", "attack"), CreateAsset("AttackOverbearing", "attack"));
        Component pickup = CreatePickup(drop);

        CallVoid(interactor, "RegisterNearbyPickup", pickup);

        Assert.That(CallBool(interactor, "TryInteractNearby"), Is.True);
        Assert.That(ReadProperty<bool>(hud, "IsVisible"), Is.True);
        Assert.That(ReadProperty<bool>(interactor, "IsChoiceOpen"), Is.True);
        Assert.That(ReadProperty<int>(hud, "SelectedOptionIndex"), Is.EqualTo(0));
        Assert.That(CallBool(hud, "MoveSelection", 1), Is.True);
        Assert.That(ReadProperty<int>(hud, "SelectedOptionIndex"), Is.EqualTo(1));

        Assert.That(CallBool(hud, "TryConfirmSelection"), Is.True);
        Assert.That(ReadProperty<bool>(hud, "IsVisible"), Is.False);
        Assert.That(ReadProperty<bool>(interactor, "IsChoiceOpen"), Is.False);
        Assert.That(ReadDefinitionIds(playerImprints), Is.EqualTo(new[] { "AttackOverbearing" }));
    }

    [Test]
    public void GetOptionTitle_UsesPlayerFacingChineseNameInsteadOfInternalId()
    {
        GameObject playerObject = CreateObject("ImprintChoiceHUDTitleTest_Player");
        playerObject.AddComponent<PlayerImprintCollection>();
        Component interactor = playerObject.AddComponent(RequireType("PlayerImprintInteractor", "LastPosition.Runtime"));
        Component hud = CreateHud(interactor);
        Component drop = CreateDrop(CreateAsset("AttackFanSector", "attack"));
        Component pickup = CreatePickup(drop);

        CallVoid(interactor, "RegisterNearbyPickup", pickup);
        Assert.That(CallBool(interactor, "TryInteractNearby"), Is.True);

        Assert.That(CallString(hud, "GetOptionTitle", 0), Is.EqualTo("前方扇形"));
    }

    private GameObject CreateObject(string objectName)
    {
        GameObject value = new GameObject(objectName);
        createdObjects.Add(value);
        return value;
    }

    private Component CreateHud(Component interactor)
    {
        GameObject hudObject = CreateObject("ImprintChoiceHUDTest_Hud");
        Component hud = hudObject.AddComponent(RequireType("ImprintChoiceHUD", "LastPosition.Development"));
        SetField(hud, "playerInteractor", interactor);
        Invoke(hud, "OnDisable");
        Invoke(hud, "OnEnable");
        return hud;
    }

    private Component CreateDrop(params UnityEngine.Object[] options)
    {
        Component drop = CreateObject("ImprintChoiceHUDTest_Drop").AddComponent(RequireType("ImprintChoiceDrop", "LastPosition.Runtime"));
        Array values = Array.CreateInstance(RequireType("CardImprintDefinitionAsset", "LastPosition.Runtime"), options.Length);
        for (int index = 0; index < options.Length; index++)
        {
            values.SetValue(options[index], index);
        }

        SetField(drop, "options", values);
        return drop;
    }

    private Component CreatePickup(Component drop)
    {
        Component pickup = CreateObject("ImprintChoiceHUDTest_Pickup").AddComponent(RequireType("ImprintPickup", "LastPosition.Runtime"));
        SetField(pickup, "choiceDrop", drop);
        return pickup;
    }

    private UnityEngine.Object CreateAsset(string imprintId, string cardId)
    {
        UnityEngine.Object asset = ScriptableObject.CreateInstance(RequireType("CardImprintDefinitionAsset", "LastPosition.Runtime"));
        createdObjects.Add(asset);
        SetField(asset, "imprintId", imprintId);
        SetField(asset, "cardId", cardId);
        SetField(asset, "weight", 1f);
        return asset;
    }

    private static Type RequireType(string typeName, string assemblyName)
    {
        Type type = Type.GetType($"{typeName}, {assemblyName}");
        Assert.That(type, Is.Not.Null, $"缺少类型 {typeName}");
        return type;
    }

    private static bool CallBool(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        return (bool)method.Invoke(target, arguments);
    }

    private static string CallString(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        return (string)method.Invoke(target, arguments);
    }

    private static void CallVoid(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        method.Invoke(target, arguments);
    }

    private static void Invoke(object target, string methodName)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, $"缺少私有方法 {methodName}");
        method.Invoke(target, null);
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        return ReadProperty<T>(target.GetType(), target, propertyName);
    }

    private static T ReadProperty<T>(Type type, object target, string propertyName)
    {
        PropertyInfo property = type.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return (T)property.GetValue(target);
    }

    private static IReadOnlyList<string> ReadDefinitionIds(Component playerImprints)
    {
        object collection = ReadProperty<object>(playerImprints, "Collection");
        object definitions = ReadProperty<object>(collection, "Definitions");
        var ids = new List<string>();
        foreach (object definition in (IEnumerable)definitions)
        {
            ids.Add(ReadProperty<string>(definition, "ImprintId"));
        }

        return ids;
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"缺少字段 {fieldName}");
        field.SetValue(target, value);
    }
}
