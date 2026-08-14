/*
 * 验证印记配置资产公开完整 Inspector 数据，并可转换为纯领域定义。
 */
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class CardImprintDefinitionAssetTests
{
    [Test]
    public void SerializedFields_ExposeAllConfigurableImprintDataWithChineseHeaders()
    {
        Type assetType = RequireType("CardImprintDefinitionAsset", "LastPosition.Runtime");
        Type parameterType = RequireType("CardImprintParameterEntry", "LastPosition.Runtime");

        AssertHeader(assetType, "imprintId", "印记 ID");
        AssertHeader(assetType, "cardId", "目标卡牌 ID");
        AssertHeader(assetType, "displayTextId", "显示文本 ID");
        AssertHeader(assetType, "archiveTextId", "档案文本 ID");
        AssertHeader(assetType, "rewardSource", "奖励来源");
        AssertHeader(assetType, "weight", "基础权重");
        AssertHeader(assetType, "grantedTagValues", "已授予 Tag");
        AssertHeader(assetType, "requiredTagValues", "所需 Tag");
        AssertHeader(assetType, "blockedTagValues", "阻塞 Tag");
        AssertHeader(assetType, "exclusionGroup", "互斥组");
        AssertHeader(assetType, "parameters", "效果数值");
        AssertHeader(parameterType, "key", "参数键");
        AssertHeader(parameterType, "value", "参数值");
    }

    [Test]
    public void CreateDefinition_MapsConfiguredEligibilityAndEffectDataToDomain()
    {
        Type assetType = RequireType("CardImprintDefinitionAsset", "LastPosition.Runtime");
        ScriptableObject asset = ScriptableObject.CreateInstance(assetType);
        try
        {
            SerializedObject serializedAsset = new SerializedObject(asset);
            SetString(serializedAsset, "imprintId", "multi-shot");
            SetString(serializedAsset, "cardId", "attack");
            SetString(serializedAsset, "displayTextId", "imprint.multi-shot.name");
            SetString(serializedAsset, "archiveTextId", "imprint.multi-shot.archive");
            serializedAsset.FindProperty("rewardSource").enumValueIndex = 1;
            serializedAsset.FindProperty("weight").floatValue = 2.5f;
            SetStrings(serializedAsset, "grantedTagValues", "MultiShot", "ProjectileSpread");
            SetStrings(serializedAsset, "requiredTagValues", "AttackBase");
            SetStrings(serializedAsset, "blockedTagValues", "Chargeable");
            SetString(serializedAsset, "exclusionGroup", "AttackForm");
            SetParameters(serializedAsset, "projectileCount", 3f, "damageMultiplier", 0.7f);
            serializedAsset.ApplyModifiedPropertiesWithoutUndo();

            object definition = assetType.GetMethod("CreateDefinition").Invoke(asset, null);

            Assert.That(ReadProperty<string>(asset, "DisplayTextId"), Is.EqualTo("imprint.multi-shot.name"));
            Assert.That(ReadProperty<string>(asset, "ArchiveTextId"), Is.EqualTo("imprint.multi-shot.archive"));
            Assert.That(ReadProperty<string>(definition, "ImprintId"), Is.EqualTo("multi-shot"));
            Assert.That(ReadProperty<string>(definition, "CardId"), Is.EqualTo("attack"));
            Assert.That(ReadProperty<object>(definition, "RewardSource").ToString(), Is.EqualTo("SearchPickup"));
            Assert.That(ReadProperty<float>(definition, "Weight"), Is.EqualTo(2.5f));
            Assert.That(ReadProperty<string>(definition, "ExclusionGroup"), Is.EqualTo("AttackForm"));
            CollectionAssert.AreEquivalent(new[] { "MultiShot", "ProjectileSpread" }, ReadValues(ReadProperty<object>(definition, "GrantedTags")));
            CollectionAssert.AreEquivalent(new[] { "AttackBase" }, ReadValues(ReadProperty<object>(definition, "RequiredTags")));
            CollectionAssert.AreEquivalent(new[] { "Chargeable" }, ReadValues(ReadProperty<object>(definition, "BlockedTags")));
            CollectionAssert.AreEquivalent(new[] { "projectileCount=3", "damageMultiplier=0.7" }, ReadParameters(ReadProperty<object>(definition, "Parameters")));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(asset);
        }
    }

    private static Type RequireType(string typeName, string assemblyName)
    {
        Type type = Type.GetType($"{typeName}, {assemblyName}");
        Assert.That(type, Is.Not.Null, $"缺少类型 {typeName}");
        return type;
    }

    private static void AssertHeader(Type type, string fieldName, string expectedHeader)
    {
        FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"缺少字段 {fieldName}");
        HeaderAttribute header = field.GetCustomAttribute<HeaderAttribute>();
        Assert.That(header, Is.Not.Null, $"字段 {fieldName} 缺少 Header");
        Assert.That(header.header, Is.EqualTo(expectedHeader));
    }

    private static void SetString(SerializedObject serializedObject, string propertyName, string value)
    {
        serializedObject.FindProperty(propertyName).stringValue = value;
    }

    private static void SetStrings(SerializedObject serializedObject, string propertyName, params string[] values)
    {
        SerializedProperty property = serializedObject.FindProperty(propertyName);
        property.arraySize = values.Length;
        for (int index = 0; index < values.Length; index++)
        {
            property.GetArrayElementAtIndex(index).stringValue = values[index];
        }
    }

    private static void SetParameters(SerializedObject serializedObject, string firstKey, float firstValue, string secondKey, float secondValue)
    {
        SerializedProperty property = serializedObject.FindProperty("parameters");
        property.arraySize = 2;
        property.GetArrayElementAtIndex(0).FindPropertyRelative("key").stringValue = firstKey;
        property.GetArrayElementAtIndex(0).FindPropertyRelative("value").floatValue = firstValue;
        property.GetArrayElementAtIndex(1).FindPropertyRelative("key").stringValue = secondKey;
        property.GetArrayElementAtIndex(1).FindPropertyRelative("value").floatValue = secondValue;
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return (T)property.GetValue(target);
    }

    private static List<string> ReadValues(object values)
    {
        var result = new List<string>();
        foreach (object value in (IEnumerable)values)
        {
            result.Add(ReadProperty<string>(value, "Value"));
        }

        return result;
    }

    private static List<string> ReadParameters(object values)
    {
        var result = new List<string>();
        foreach (object value in (IEnumerable)values)
        {
            result.Add($"{ReadProperty<string>(value, "Key")}={ReadProperty<float>(value, "Value")}");
        }

        return result;
    }
}
