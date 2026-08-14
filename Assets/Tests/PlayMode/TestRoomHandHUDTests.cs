/*
 * 验证 TestRoom 灰盒手牌 HUD 的显示、反馈与可调参数规则。
 */
// 引入反射类型，用于在 HUD 尚未实现时保持红灯测试可编译。
using System;
// 引入泛型列表类型，用于构造满手牌状态。
using System.Collections.Generic;
// 引入反射成员类型，用于读取私有测试状态。
using System.Reflection;
// 引入 NUnit 断言工具。
using NUnit.Framework;
// 引入 Unity 基础组件类型。
using UnityEngine;

// 定义 TestRoom 最小手牌 HUD 的 PlayMode 测试。
public class TestRoomHandHUDTests
{
    // 验证不可用反馈在一秒冷却内只触发一次。
    [Test]
    public void HandHud_ThrottlesUnavailableFeedbackForOneSecond()
    {
        // 查找尚未实现的 HUD 运行时类型。
        Type hudType = Type.GetType("TestRoomHandHUD, LastPosition.Development");
        // 断言 HUD 类型存在。
        Assert.That(hudType, Is.Not.Null);
        // 创建隔离的 HUD 测试物体。
        GameObject hudObject = new GameObject("HandHudFeedbackTest");
        // 添加运行时蜂鸣所需的音频组件。
        hudObject.AddComponent<AudioSource>();
        // 添加受测 HUD 组件。
        Component hud = hudObject.AddComponent(hudType);
        // 查找触发不可用反馈的入口。
        MethodInfo tryShowUnavailableFeedback = hudType.GetMethod("TryShowUnavailableFeedback");
        // 断言反馈入口存在。
        Assert.That(tryShowUnavailableFeedback, Is.Not.Null);
        // 断言首次不可用反馈会触发。
        Assert.That((bool)tryShowUnavailableFeedback.Invoke(hud, null), Is.True);
        // 断言同一秒内的第二次不可用反馈被节流。
        Assert.That((bool)tryShowUnavailableFeedback.Invoke(hud, null), Is.False);
        // 清理临时 HUD 测试物体。
        UnityEngine.Object.DestroyImmediate(hudObject);
    }

    // 验证达到手牌上限时 HUD 只隐藏补牌进度。
    [Test]
    public void HandHud_HidesDrawProgressOnlyAtHandLimit()
    {
        // 查找尚未实现的 HUD 运行时类型。
        Type hudType = Type.GetType("TestRoomHandHUD, LastPosition.Development");
        // 断言 HUD 类型存在。
        Assert.That(hudType, Is.Not.Null);
        // 创建隔离的玩家测试物体。
        GameObject playerObject = new GameObject("HandHudPlayerTest");
        // 添加生命组件以满足战斗组件依赖。
        PlayerHealthTestFactory.AddConfigured(playerObject);
        // 添加受测玩家战斗组件。
        PlayerCombat playerCombat = playerObject.AddComponent<PlayerCombat>();
        // 读取战斗组件初始化的手牌控制器。
        HandController hand = playerCombat.Hand;
        // 将手牌填满至固定上限。
        SetCards(hand, CardType.Attack, CardType.Dodge, CardType.Heal, CardType.Attack, CardType.Dodge);
        // 创建隔离的 HUD 测试物体。
        GameObject hudObject = new GameObject("HandHudVisibilityTest");
        // 添加运行时蜂鸣所需的音频组件。
        hudObject.AddComponent<AudioSource>();
        // 添加受测 HUD 组件。
        Component hud = hudObject.AddComponent(hudType);
        // 查找 HUD 的玩家战斗组件字段。
        FieldInfo playerCombatField = hudType.GetField("playerCombat", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言玩家战斗组件字段存在。
        Assert.That(playerCombatField, Is.Not.Null);
        // 将测试玩家战斗组件绑定给 HUD。
        playerCombatField.SetValue(hud, playerCombat);
        // 查找补牌进度可见性属性。
        PropertyInfo isDrawProgressVisible = hudType.GetProperty("IsDrawProgressVisible");
        // 断言补牌进度可见性属性存在。
        Assert.That(isDrawProgressVisible, Is.Not.Null);
        // 断言满手时补牌进度隐藏。
        Assert.That((bool)isDrawProgressVisible.GetValue(hud), Is.False);
        // 移除一张手牌以恢复补牌空间。
        RemoveLastCard(hand);
        // 断言未满手时补牌进度重新显示。
        Assert.That((bool)isDrawProgressVisible.GetValue(hud), Is.True);
        // 清理临时 HUD 测试物体。
        UnityEngine.Object.DestroyImmediate(hudObject);
        // 清理临时玩家测试物体。
        UnityEngine.Object.DestroyImmediate(playerObject);
    }

    // 验证 HUD 在 Inspector 暴露整体缩放与类型颜色字段。
    [Test]
    public void HandHud_ExposesInspectorFieldsForScaleAndColors()
    {
        // 查找 HUD 运行时类型。
        Type hudType = Type.GetType("TestRoomHandHUD, LastPosition.Development");
        // 断言 HUD 类型存在。
        Assert.That(hudType, Is.Not.Null);
        // 查找整体缩放字段。
        FieldInfo uiScale = hudType.GetField("uiScale", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言整体缩放字段存在。
        Assert.That(uiScale, Is.Not.Null);
        // 断言整体缩放字段可在 Inspector 调整。
        Assert.That(uiScale.GetCustomAttribute<SerializeField>(), Is.Not.Null);
        // 断言整体缩放字段使用安全范围。
        Assert.That(uiScale.GetCustomAttribute<UnityEngine.RangeAttribute>(), Is.Not.Null);
        // 验证攻击、闪避、恢复与补牌条颜色均可在 Inspector 调整。
        AssertSerializedColorField(hudType, "attackCardColor");
        AssertSerializedColorField(hudType, "dodgeCardColor");
        AssertSerializedColorField(hudType, "healCardColor");
        AssertSerializedColorField(hudType, "drawProgressColor");
    }

    // 将测试手牌替换为指定类型序列。
    private static void SetCards(HandController hand, params CardType[] cardTypes)
    {
        hand.Restore(cardTypes);
    }

    // 从测试手牌末尾移除一张牌。
    private static void RemoveLastCard(HandController hand)
    {
        hand.TryUse(hand.Cards[hand.Count - 1]);
    }

    // 断言指定颜色字段存在且可在 Inspector 调整。
    private static void AssertSerializedColorField(Type hudType, string fieldName)
    {
        // 查找指定的私有颜色字段。
        FieldInfo field = hudType.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言颜色字段存在。
        Assert.That(field, Is.Not.Null);
        // 断言颜色字段的类型为 Unity 颜色。
        Assert.That(field.FieldType, Is.EqualTo(typeof(Color)));
        // 断言颜色字段可在 Inspector 调整。
        Assert.That(field.GetCustomAttribute<SerializeField>(), Is.Not.Null);
    }

}
