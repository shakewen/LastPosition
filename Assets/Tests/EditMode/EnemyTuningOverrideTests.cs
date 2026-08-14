// 引入反射类型以先验证尚未实现的敌人调参接口。
using System;
// 引入反射字段与方法类型。
using System.Reflection;
// 引入 NUnit 断言工具。
using NUnit.Framework;
// 引入 Unity 对象和组件类型。
using UnityEngine;

// 定义敌人字段级覆盖规则的 EditMode 测试。
public class EnemyTuningOverrideTests
{
    // 验证未勾选字段始终读取 Profile 的当前值。
    [Test]
    public void Resolve_WhenSensingRangeOverrideIsDisabled_UsesUpdatedProfileValue()
    {
        // 创建受测的默认配置资产。
        ScriptableObject profile = CreateProfile();
        // 创建受测的场景覆盖组件。
        Component tuningOverride = CreateOverride();
        // 写入 Profile 的初始感应距离。
        SetField(profile, "sensingRange", 6f);
        // 保持感应距离覆盖开关关闭。
        SetField(tuningOverride, "useSensingRangeOverride", false);
        // 第一次解析配置。
        object firstTuning = Resolve(tuningOverride, profile);
        // 断言未覆盖字段读取初始 Profile 值。
        Assert.That(ReadFloat(firstTuning, "SensingRange"), Is.EqualTo(6f));
        // 修改同一 Profile 的默认感应距离。
        SetField(profile, "sensingRange", 9f);
        // 第二次解析配置。
        object secondTuning = Resolve(tuningOverride, profile);
        // 断言未覆盖字段随 Profile 更新。
        Assert.That(ReadFloat(secondTuning, "SensingRange"), Is.EqualTo(9f));
        // 清理覆盖组件所在对象。
        UnityEngine.Object.DestroyImmediate(tuningOverride.gameObject);
        // 清理默认配置资产。
        UnityEngine.Object.DestroyImmediate(profile);
    }

    // 验证勾选字段只使用组件上的覆盖值。
    [Test]
    public void Resolve_WhenDashSpeedOverrideIsEnabled_UsesOverrideValue()
    {
        // 创建受测的默认配置资产。
        ScriptableObject profile = CreateProfile();
        // 创建受测的场景覆盖组件。
        Component tuningOverride = CreateOverride();
        // 写入 Profile 的默认冲刺速度。
        SetField(profile, "dashSpeed", 8f);
        // 开启冲刺速度字段覆盖。
        SetField(tuningOverride, "useDashSpeedOverride", true);
        // 写入组件上的冲刺速度覆盖值。
        SetField(tuningOverride, "dashSpeedOverride", 14f);
        // 解析最终配置。
        object tuning = Resolve(tuningOverride, profile);
        // 断言勾选字段读取组件覆盖值。
        Assert.That(ReadFloat(tuning, "DashSpeed"), Is.EqualTo(14f));
        // 清理覆盖组件所在对象。
        UnityEngine.Object.DestroyImmediate(tuningOverride.gameObject);
        // 清理默认配置资产。
        UnityEngine.Object.DestroyImmediate(profile);
    }

    // 验证勾选远程弹体伤害时只使用组件上的独立覆盖值。
    [Test]
    public void Resolve_WhenProjectileDamageOverrideIsEnabled_UsesOverrideValue()
    {
        // 创建受测的默认配置资产。
        ScriptableObject profile = CreateProfile();
        // 创建受测的场景覆盖组件。
        Component tuningOverride = CreateOverride();
        // 写入 Profile 的默认远程弹体伤害。
        SetField(profile, "projectileDamage", 7);
        // 开启远程弹体伤害字段覆盖。
        SetField(tuningOverride, "useProjectileDamageOverride", true);
        // 写入组件上的远程弹体伤害覆盖值。
        SetField(tuningOverride, "projectileDamageOverride", 19);
        // 解析最终配置。
        object tuning = Resolve(tuningOverride, profile);
        // 断言勾选字段读取组件覆盖值。
        Assert.That(ReadInt(tuning, "ProjectileDamage"), Is.EqualTo(19));
        // 清理覆盖组件所在对象。
        UnityEngine.Object.DestroyImmediate(tuningOverride.gameObject);
        // 清理默认配置资产。
        UnityEngine.Object.DestroyImmediate(profile);
    }

    // 创建默认敌人配置资产。
    private static ScriptableObject CreateProfile()
    {
        // 查找待实现的敌人配置类型。
        Type profileType = Type.GetType("EnemyProfile, LastPosition.Runtime");
        // 断言敌人配置类型存在。
        Assert.That(profileType, Is.Not.Null);
        // 创建内存中的默认配置资产。
        return ScriptableObject.CreateInstance(profileType);
    }

    // 创建敌人字段覆盖组件。
    private static Component CreateOverride()
    {
        // 查找待实现的字段覆盖类型。
        Type overrideType = Type.GetType("EnemyTuningOverride, LastPosition.Runtime");
        // 断言字段覆盖类型存在。
        Assert.That(overrideType, Is.Not.Null);
        // 创建临时场景对象。
        GameObject gameObject = new GameObject("EnemyTuningOverrideTest");
        // 添加字段覆盖组件。
        return gameObject.AddComponent(overrideType);
    }

    // 通过正式解析接口读取最终数值。
    private static object Resolve(Component tuningOverride, ScriptableObject profile)
    {
        // 查找公开的配置解析入口。
        MethodInfo resolve = tuningOverride.GetType().GetMethod("Resolve");
        // 断言配置解析入口存在。
        Assert.That(resolve, Is.Not.Null);
        // 调用解析入口并返回最终配置。
        return resolve.Invoke(tuningOverride, new object[] { profile });
    }

    // 读取最终配置中的浮点属性。
    private static float ReadFloat(object tuning, string propertyName)
    {
        // 查找目标只读属性。
        PropertyInfo property = tuning.GetType().GetProperty(propertyName);
        // 断言目标属性存在。
        Assert.That(property, Is.Not.Null);
        // 返回属性的浮点数值。
        return (float)property.GetValue(tuning);
    }

    // 读取最终配置中的整数属性。
    private static int ReadInt(object tuning, string propertyName)
    {
        // 查找目标只读属性。
        PropertyInfo property = tuning.GetType().GetProperty(propertyName);
        // 断言目标属性存在。
        Assert.That(property, Is.Not.Null);
        // 返回属性的整数数值。
        return (int)property.GetValue(tuning);
    }

    // 写入受测对象的私有序列化字段。
    private static void SetField(object target, string fieldName, object value)
    {
        // 查找目标私有字段。
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言目标字段存在。
        Assert.That(field, Is.Not.Null);
        // 写入测试所需的值。
        field.SetValue(target, value);
    }
}
