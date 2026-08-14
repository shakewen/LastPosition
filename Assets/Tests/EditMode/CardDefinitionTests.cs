// 引入反射类型，用于先验证尚未实现的卡牌定义接口。
using System;
// 引入 Unity 编辑器序列化工具。
using UnityEditor;
// 引入 NUnit 断言工具。
using NUnit.Framework;
// 引入 Unity 资源基类。
using UnityEngine;

// 定义基础卡牌数据的 EditMode 测试。
public class CardDefinitionTests
{
    // 验证卡牌定义保存基础牌所需字段。
    [Test]
    public void SerializedFields_ExposeConfiguredCardValues()
    {
        // 查找运行时程序集中的卡牌定义类型。
        Type cardDefinitionType = Type.GetType("CardDefinition, LastPosition.Runtime");
        // 断言卡牌定义类型存在。
        Assert.That(cardDefinitionType, Is.Not.Null);
        // 创建隔离的卡牌定义实例。
        ScriptableObject cardDefinition = ScriptableObject.CreateInstance(cardDefinitionType);
        // 创建序列化访问入口。
        SerializedObject serializedDefinition = new SerializedObject(cardDefinition);
        serializedDefinition.FindProperty("cardId").stringValue = "attack";
        // 写入攻击牌类型。
        serializedDefinition.FindProperty("cardType").enumValueIndex = (int)CardType.Attack;
        // 写入开发用显示名。
        serializedDefinition.FindProperty("displayName").stringValue = "Attack";
        // 写入等权发牌权重。
        serializedDefinition.FindProperty("weight").floatValue = 1f;
        // 写入攻击数值。
        serializedDefinition.FindProperty("value").floatValue = 10f;
        // 应用序列化修改。
        serializedDefinition.ApplyModifiedPropertiesWithoutUndo();
        // 查找卡牌类型属性。
        var cardType = cardDefinitionType.GetProperty("CardType");
        var cardId = cardDefinitionType.GetProperty("CardId");
        // 查找显示名属性。
        var displayName = cardDefinitionType.GetProperty("DisplayName");
        // 查找权重属性。
        var weight = cardDefinitionType.GetProperty("Weight");
        // 查找数值属性。
        var value = cardDefinitionType.GetProperty("Value");
        // 断言卡牌类型属性存在。
        Assert.That(cardType, Is.Not.Null);
        Assert.That(cardId, Is.Not.Null);
        // 断言显示名属性存在。
        Assert.That(displayName, Is.Not.Null);
        // 断言权重属性存在。
        Assert.That(weight, Is.Not.Null);
        // 断言数值属性存在。
        Assert.That(value, Is.Not.Null);
        // 断言卡牌类型读取正确。
        Assert.That((CardType)cardType.GetValue(cardDefinition), Is.EqualTo(CardType.Attack));
        Assert.That((string)cardId.GetValue(cardDefinition), Is.EqualTo("attack"));
        // 断言显示名读取正确。
        Assert.That((string)displayName.GetValue(cardDefinition), Is.EqualTo("Attack"));
        // 断言权重读取正确。
        Assert.That((float)weight.GetValue(cardDefinition), Is.EqualTo(1f));
        // 断言数值读取正确。
        Assert.That((float)value.GetValue(cardDefinition), Is.EqualTo(10f));
        // 清理临时资源。
        UnityEngine.Object.DestroyImmediate(cardDefinition);
    }
}
