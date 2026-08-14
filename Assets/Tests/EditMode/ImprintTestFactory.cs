/*
 * 为纯领域印记测试创建反射式构造、调用和读取工具。
 */
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

internal static class ImprintTestFactory
{
    public static object CreateCollection()
    {
        return Activator.CreateInstance(RequireType("Imprints.ImprintCollection"));
    }

    public static object CreateSelector()
    {
        return Activator.CreateInstance(RequireType("Imprints.ImprintCandidateSelector"));
    }

    public static object CreateResolver()
    {
        return Activator.CreateInstance(RequireType("Imprints.CardEffectResolver"));
    }

    public static object CreateDefinition(
        string imprintId,
        string cardId,
        string rewardSource,
        float weight,
        string exclusionGroup = null,
        string[] grantedTags = null,
        string[] requiredTags = null,
        string[] blockedTags = null,
        string[] parameterKeys = null,
        float[] parameterValues = null)
    {
        Type definitionType = RequireType("Imprints.CardImprintDefinition");
        Type sourceType = RequireType("Imprints.ImprintRewardSource");
        Type tagType = RequireType("Imprints.CardTag");
        Type parameterType = RequireType("Imprints.ImprintParameter");

        return Activator.CreateInstance(
            definitionType,
            imprintId,
            cardId,
            Enum.Parse(sourceType, rewardSource),
            weight,
            CreateTags(tagType, grantedTags),
            CreateTags(tagType, requiredTags),
            CreateTags(tagType, blockedTags),
            exclusionGroup,
            CreateParameters(parameterType, parameterKeys, parameterValues));
    }

    public static object CreateTag(string value)
    {
        return Activator.CreateInstance(RequireType("Imprints.CardTag"), value);
    }

    public static object CreateRewardSource(string name)
    {
        return Enum.Parse(RequireType("Imprints.ImprintRewardSource"), name);
    }

    public static Array CreateDefinitions(params object[] definitions)
    {
        Type definitionType = RequireType("Imprints.CardImprintDefinition");
        Array values = Array.CreateInstance(definitionType, definitions.Length);
        for (int index = 0; index < definitions.Length; index++)
        {
            values.SetValue(definitions[index], index);
        }

        return values;
    }

    public static bool CallBool(object target, string methodName, params object[] arguments)
    {
        return (bool)Call(target, methodName, arguments);
    }

    public static object Call(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        return method.Invoke(target, arguments);
    }

    public static List<string> ReadImprintIds(object values)
    {
        Assert.That(values, Is.InstanceOf<IEnumerable>());
        var ids = new List<string>();
        foreach (object value in (IEnumerable)values)
        {
            PropertyInfo property = value.GetType().GetProperty("ImprintId");
            Assert.That(property, Is.Not.Null, "缺少 ImprintId 属性");
            ids.Add((string)property.GetValue(value));
        }

        return ids;
    }

    private static Type RequireType(string suffix)
    {
        Type type = Type.GetType($"LastPosition.Domain.{suffix}, LastPosition.Domain");
        Assert.That(type, Is.Not.Null, $"缺少领域类型 {suffix}");
        return type;
    }

    private static Array CreateTags(Type tagType, string[] values)
    {
        int length = values == null ? 0 : values.Length;
        Array tags = Array.CreateInstance(tagType, length);
        for (int index = 0; index < length; index++)
        {
            tags.SetValue(Activator.CreateInstance(tagType, values[index]), index);
        }

        return tags;
    }

    private static Array CreateParameters(Type parameterType, string[] keys, float[] values)
    {
        int length = keys == null ? 0 : keys.Length;
        Assert.That(values == null ? 0 : values.Length, Is.EqualTo(length), "印记参数键和值数量必须一致");
        Array parameters = Array.CreateInstance(parameterType, length);
        for (int index = 0; index < length; index++)
        {
            parameters.SetValue(Activator.CreateInstance(parameterType, keys[index], values[index]), index);
        }

        return parameters;
    }
}
