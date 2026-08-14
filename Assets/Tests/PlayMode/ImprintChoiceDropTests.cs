/*
 * 验证一批地面印记能打开同一份二选一会话，并在选中后只结算一次。
 */
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class ImprintChoiceDropTests
{
    private static object openedSession;
    private static object resolvedDefinition;

    [Test]
    public void TryOpenChoice_PublishesOneSharedTwoOptionSession()
    {
        GameObject dropObject = new GameObject("ImprintChoiceDropTest_Drop");
        UnityEngine.Object first = CreateAsset("fan-sector", "attack");
        UnityEngine.Object second = CreateAsset("multi-shot", "attack");
        try
        {
            Component drop = AddDropComponent(dropObject, first, second);
            openedSession = null;
            AddEventHandler(drop, "ChoiceOpened", nameof(CaptureOpened));

            Assert.That(CallBool(drop, "TryOpenChoice", CreateCollection()), Is.True);
            Assert.That(openedSession, Is.Not.Null);
            Assert.That(ReadOptionIds(openedSession, "Options"), Is.EqualTo(new[] { "fan-sector", "multi-shot" }));
            Assert.That(ReadProperty<object>(drop, "Session"), Is.SameAs(openedSession));
            Assert.That(CallBool(drop, "TryOpenChoice", CreateCollection()), Is.False);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(dropObject);
            UnityEngine.Object.DestroyImmediate(first);
            UnityEngine.Object.DestroyImmediate(second);
        }
    }

    [Test]
    public void TrySelect_GrantsTheSelectedDefinitionAndPublishesOneResolution()
    {
        GameObject dropObject = new GameObject("ImprintChoiceDropTest_Drop");
        UnityEngine.Object first = CreateAsset("fan-sector", "attack");
        UnityEngine.Object second = CreateAsset("multi-shot", "attack");
        try
        {
            Component drop = AddDropComponent(dropObject, first, second);
            object collection = CreateCollection();
            resolvedDefinition = null;
            AddEventHandler(drop, "ChoiceResolved", nameof(CaptureResolved));

            Assert.That(CallBool(drop, "TryOpenChoice", collection), Is.True);
            Assert.That(CallBool(drop, "TrySelect", "fan-sector"), Is.True);
            Assert.That(resolvedDefinition, Is.Not.Null);
            Assert.That(ReadProperty<string>(resolvedDefinition, "ImprintId"), Is.EqualTo("fan-sector"));
            Assert.That(ReadOptionIds(collection, "Definitions"), Is.EqualTo(new[] { "fan-sector" }));
            Assert.That(CallBool(drop, "TrySelect", "multi-shot"), Is.False);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(dropObject);
            UnityEngine.Object.DestroyImmediate(first);
            UnityEngine.Object.DestroyImmediate(second);
        }
    }

    [Test]
    public void TryOpenChoice_WithOneOption_OpensAndResolvesThatOption()
    {
        GameObject dropObject = new GameObject("ImprintChoiceDropTest_SingleOption");
        UnityEngine.Object option = CreateAsset("fan-sector", "attack");
        try
        {
            Component drop = AddDropComponent(dropObject, option);
            object collection = CreateCollection();

            Assert.That(CallBool(drop, "TryOpenChoice", collection), Is.True);
            Assert.That(ReadOptionIds(GetProperty(drop, "Session"), "Options"), Is.EqualTo(new[] { "fan-sector" }));
            Assert.That(CallBool(drop, "TrySelect", "fan-sector"), Is.True);
            Assert.That(ReadOptionIds(collection, "Definitions"), Is.EqualTo(new[] { "fan-sector" }));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(dropObject);
            UnityEngine.Object.DestroyImmediate(option);
        }
    }

    [Test]
    public void TryInteract_ResolvesSharedDropAndHidesBothPickups()
    {
        GameObject dropObject = new GameObject("ImprintPickupTest_Drop");
        GameObject firstPickupObject = new GameObject("ImprintPickupTest_First");
        GameObject secondPickupObject = new GameObject("ImprintPickupTest_Second");
        UnityEngine.Object first = CreateAsset("fan-sector", "attack");
        UnityEngine.Object second = CreateAsset("multi-shot", "attack");
        try
        {
            Component drop = AddDropComponent(dropObject, first, second);
            Component firstPickup = AddPickupComponent(firstPickupObject, drop);
            Component secondPickup = AddPickupComponent(secondPickupObject, drop);
            object collection = CreateCollection();

            Assert.That(CallBool(firstPickup, "TryInteract", collection), Is.True);
            Assert.That(CallBool(secondPickup, "TryInteract", collection), Is.False);
            Assert.That(CallBool(drop, "TrySelect", "fan-sector"), Is.True);
            Assert.That(firstPickupObject.activeSelf, Is.False);
            Assert.That(secondPickupObject.activeSelf, Is.False);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(dropObject);
            UnityEngine.Object.DestroyImmediate(firstPickupObject);
            UnityEngine.Object.DestroyImmediate(secondPickupObject);
            UnityEngine.Object.DestroyImmediate(first);
            UnityEngine.Object.DestroyImmediate(second);
        }
    }

    [Test]
    public void TryInteractNearby_WhenPlayerEntersPickupRange_OpensChoiceForThatPlayersCollection()
    {
        GameObject dropObject = new GameObject("ImprintPickupInteractionTest_Drop");
        GameObject pickupObject = new GameObject("ImprintPickupInteractionTest_Pickup");
        GameObject playerObject = new GameObject("ImprintPickupInteractionTest_Player");
        UnityEngine.Object option = CreateAsset("fan-sector", "attack");
        try
        {
            Component drop = AddDropComponent(dropObject, option);
            Component pickup = AddPickupComponent(pickupObject, drop);
            Component playerImprints = playerObject.AddComponent<PlayerImprintCollection>();
            Component interactor = playerObject.AddComponent(RequireType("PlayerImprintInteractor", "LastPosition.Runtime"));
            BoxCollider2D playerCollider = playerObject.AddComponent<BoxCollider2D>();

            Invoke(pickup, "OnTriggerEnter2D", playerCollider);

            Assert.That(CallBool(interactor, "TryInteractNearby"), Is.True);
            Assert.That(ReadOptionIds(GetProperty(playerImprints, "Collection"), "Definitions"), Is.Empty);
            Assert.That(ReadProperty<object>(drop, "Session"), Is.Not.Null);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(dropObject);
            UnityEngine.Object.DestroyImmediate(pickupObject);
            UnityEngine.Object.DestroyImmediate(playerObject);
            UnityEngine.Object.DestroyImmediate(option);
        }
    }

    private static Component AddDropComponent(GameObject dropObject, params UnityEngine.Object[] options)
    {
        Type dropType = RequireType("ImprintChoiceDrop", "LastPosition.Runtime");
        Component drop = dropObject.AddComponent(dropType);
        Array values = Array.CreateInstance(RequireType("CardImprintDefinitionAsset", "LastPosition.Runtime"), options.Length);
        for (int index = 0; index < options.Length; index++)
        {
            values.SetValue(options[index], index);
        }

        SetField(drop, "options", values);
        return drop;
    }

    private static Component AddPickupComponent(GameObject pickupObject, Component drop)
    {
        Component pickup = pickupObject.AddComponent(RequireType("ImprintPickup", "LastPosition.Runtime"));
        SetField(pickup, "choiceDrop", drop);
        pickupObject.SetActive(false);
        pickupObject.SetActive(true);
        return pickup;
    }

    private static UnityEngine.Object CreateAsset(string imprintId, string cardId)
    {
        UnityEngine.Object asset = ScriptableObject.CreateInstance(RequireType("CardImprintDefinitionAsset", "LastPosition.Runtime"));
        SetField(asset, "imprintId", imprintId);
        SetField(asset, "cardId", cardId);
        SetField(asset, "weight", 1f);
        return asset;
    }

    private static object CreateCollection()
    {
        return Activator.CreateInstance(RequireType("LastPosition.Domain.Imprints.ImprintCollection", "LastPosition.Domain"));
    }

    private static bool CallBool(Component component, string methodName, params object[] arguments)
    {
        MethodInfo method = component.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        return (bool)method.Invoke(component, arguments);
    }

    private static void Invoke(Component component, string methodName, params object[] arguments)
    {
        MethodInfo method = component.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        method.Invoke(component, arguments);
    }

    private static void AddEventHandler(Component component, string eventName, string callbackName)
    {
        EventInfo eventInfo = component.GetType().GetEvent(eventName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(eventInfo, Is.Not.Null, $"缺少事件 {eventName}");
        MethodInfo callback = typeof(ImprintChoiceDropTests).GetMethod(callbackName, BindingFlags.Static | BindingFlags.NonPublic);
        eventInfo.AddEventHandler(component, Delegate.CreateDelegate(eventInfo.EventHandlerType, callback));
    }

    private static void CaptureOpened(object value)
    {
        openedSession = value;
    }

    private static void CaptureResolved(object value)
    {
        resolvedDefinition = value;
    }

    private static IReadOnlyList<string> ReadOptionIds(object target, string propertyName)
    {
        var ids = new List<string>();
        foreach (object definition in (IEnumerable)ReadProperty<object>(target, propertyName))
        {
            ids.Add(ReadProperty<string>(definition, "ImprintId"));
        }

        return ids;
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return (T)property.GetValue(target);
    }

    private static object GetProperty(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return property.GetValue(target);
    }

    private static Type RequireType(string typeName, string assemblyName)
    {
        Type type = Type.GetType($"{typeName}, {assemblyName}");
        Assert.That(type, Is.Not.Null, $"缺少类型 {typeName}");
        return type;
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"缺少字段 {fieldName}");
        field.SetValue(target, value);
    }
}
