/*
 * 验证玩家靠近地面印记时会显示 F 键交互提示。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class ImprintInteractionPromptViewTests
{
    [Test]
    public void IsVisible_WhenPickupIsNearby_ShowsFInteractionPrompt()
    {
        GameObject playerObject = new GameObject("ImprintPromptPlayerTest");
        GameObject pickupObject = new GameObject("ImprintPromptPickupTest");
        try
        {
            playerObject.AddComponent<PlayerImprintCollection>();
            Component interactor = playerObject.AddComponent(RequireType("PlayerImprintInteractor"));
            Component prompt = playerObject.AddComponent(RequireType("ImprintInteractionPromptView", "LastPosition.Development"));
            Component pickup = pickupObject.AddComponent(RequireType("ImprintPickup"));

            Invoke(interactor, "RegisterNearbyPickup", pickup);

            Assert.That(ReadProperty<bool>(prompt, "IsVisible"), Is.True);
            Assert.That(ReadProperty<string>(prompt, "PromptText"), Does.Contain("F"));

            Invoke(interactor, "UnregisterNearbyPickup", pickup);
            Assert.That(ReadProperty<bool>(prompt, "IsVisible"), Is.False);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(pickupObject);
            UnityEngine.Object.DestroyImmediate(playerObject);
        }
    }

    private static Type RequireType(string typeName, string assemblyName = "LastPosition.Runtime")
    {
        Type type = Type.GetType($"{typeName}, {assemblyName}");
        Assert.That(type, Is.Not.Null, $"缺少类型 {typeName}");
        return type;
    }

    private static void Invoke(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        method.Invoke(target, arguments);
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return (T)property.GetValue(target);
    }
}
