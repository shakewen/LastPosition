/*
 * 验证测试房开发信息只读取两类敌人与玩家的已有状态。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// 定义仅测试房开发信息的 PlayMode 测试。
public sealed class TestRoomDebugHUDTests
{
    // 验证近战锁点前摇会提供可读的调试状态。
    [Test]
    public void EnemyController_DuringMeleeWindup_ReportsDashWindupDebugState()
    {
        // 查找敌人控制器类型。
        Type controllerType = Type.GetType("EnemyController, LastPosition.Runtime");
        // 断言敌人控制器类型存在。
        Assert.That(controllerType, Is.Not.Null);
        // 创建近战锁定的玩家目标。
        GameObject playerObject = new GameObject("DebugHudMeleeTargetTest");
        // 将玩家放入冲刺范围内。
        playerObject.transform.position = Vector3.right;
        // 创建近战 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 配置为近战。
        SetPrivateField(profile, "enemyType", EnemyType.Melee);
        // 配置足够大的感应范围。
        SetPrivateField(profile, "sensingRange", 5f);
        // 配置覆盖当前距离的冲刺范围。
        SetPrivateField(profile, "dashDistance", 2f);
        // 配置尚未结束的前摇时长。
        SetPrivateField(profile, "attackWindupDuration", 0.5f);
        // 创建受测近战敌人。
        GameObject enemyObject = new GameObject("DebugHudMeleeControllerTest");
        // 添加敌人控制器。
        Component controller = enemyObject.AddComponent(controllerType);
        // 写入近战 Profile。
        SetPrivateField(controller, "profile", profile);
        // 写入玩家目标。
        SetPrivateField(controller, "player", playerObject.transform);
        // 查找确定性状态推进入口。
        MethodInfo tick = controllerType.GetMethod("Tick", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言推进入口存在。
        Assert.That(tick, Is.Not.Null);
        // 推进未结束的锁点前摇。
        tick.Invoke(controller, new object[] { 0.1f });
        // 查找 HUD 读取的公开调试状态。
        PropertyInfo debugState = controllerType.GetProperty("DebugState", BindingFlags.Instance | BindingFlags.Public);
        // 断言调试状态存在。
        Assert.That(debugState, Is.Not.Null);
        // 断言当前状态明确表示近战锁点前摇。
        Assert.That(debugState.GetValue(controller).ToString(), Is.EqualTo("MeleeDashWindup"));
        // 清理敌人对象。
        UnityEngine.Object.DestroyImmediate(enemyObject);
        // 清理 Profile。
        UnityEngine.Object.DestroyImmediate(profile);
        // 清理玩家对象。
        UnityEngine.Object.DestroyImmediate(playerObject);
    }

    // 验证 HUD 只暴露已确认的三项布局调参字段。
    [Test]
    public void DebugHud_ExposesOnlyConfirmedLayoutFields()
    {
        // 查找待实现的 HUD 类型。
        Type hudType = Type.GetType("TestRoomDebugHUD, LastPosition.Development");
        // 断言 HUD 类型存在。
        Assert.That(hudType, Is.Not.Null);
        // 断言 HUD 整体缩放可在 Inspector 调整。
        AssertSerializedField(hudType, "uiScale");
        // 断言左上角边距可在 Inspector 调整。
        AssertSerializedField(hudType, "screenOffset");
        // 断言信息行间距可在 Inspector 调整。
        AssertSerializedField(hudType, "lineHeight");
        // 断言 HUD 不持有手牌控制器字段。
        Assert.That(hudType.GetField("handController", BindingFlags.Instance | BindingFlags.NonPublic), Is.Null);
        // 断言 HUD 不持有补牌进度字段。
        Assert.That(hudType.GetField("drawProgress", BindingFlags.Instance | BindingFlags.NonPublic), Is.Null);
    }

    // 断言字段存在且可由 Inspector 序列化。
    private static void AssertSerializedField(Type type, string fieldName)
    {
        // 查找目标私有字段。
        FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言目标字段存在。
        Assert.That(field, Is.Not.Null);
        // 断言字段带有序列化标记。
        Assert.That(field.IsDefined(typeof(SerializeField), false), Is.True);
    }

    // 通过反射写入测试对象的私有字段。
    private static void SetPrivateField(object target, string fieldName, object value)
    {
        // 查找目标私有字段。
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言目标字段存在。
        Assert.That(field, Is.Not.Null);
        // 写入测试需要的字段值。
        field.SetValue(target, value);
    }
}
