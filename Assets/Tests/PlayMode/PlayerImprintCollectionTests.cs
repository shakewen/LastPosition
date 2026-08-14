/*
 * 验证玩家在单局内持有唯一印记集合，并能在新局开始时重置。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class PlayerImprintCollectionTests
{
    [Test]
    public void ResetRun_ReplacesTheCurrentImprintCollection()
    {
        GameObject player = new GameObject("PlayerImprintCollectionTest_Player");
        try
        {
            Component holder = player.AddComponent(RequireType("PlayerImprintCollection", "LastPosition.Runtime"));
            object firstCollection = GetProperty(holder, "Collection");

            Invoke(holder, "ResetRun");

            Assert.That(firstCollection, Is.Not.Null);
            Assert.That(GetProperty(holder, "Collection"), Is.Not.SameAs(firstCollection));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(player);
        }
    }

    private static Type RequireType(string typeName, string assemblyName)
    {
        Type type = Type.GetType($"{typeName}, {assemblyName}");
        Assert.That(type, Is.Not.Null, $"缺少类型 {typeName}");
        return type;
    }

    private static object GetProperty(Component component, string propertyName)
    {
        PropertyInfo property = component.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return property.GetValue(component);
    }

    private static void Invoke(Component component, string methodName)
    {
        MethodInfo method = component.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        method.Invoke(component, null);
    }
}
