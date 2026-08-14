// 引入反射工具，用于先验证尚未实现的模型接口。
using System.Reflection;
// 引入 NUnit 断言工具。
using NUnit.Framework;
// 引入 Unity 基础组件类型。
using UnityEngine;

// 定义玩家模型的 PlayMode 测试。
public class PlayerModelTests
{
    // 验证玩家初始存活且可被标记为死亡。
    [Test]
    public void MarkDead_ChangesPlayerFromAliveToDead()
    {
        // 创建隔离的玩家物体。
        GameObject player = new GameObject("PlayerModelTest");
        // 添加受测玩家模型。
        PlayerModel model = player.AddComponent<PlayerModel>();
        // 查找存活状态属性。
        PropertyInfo isAlive = model.GetType().GetProperty("IsAlive");
        // 断言存活状态属性存在。
        Assert.That(isAlive, Is.Not.Null);
        // 查找死亡状态入口。
        MethodInfo markDead = model.GetType().GetMethod("MarkDead");
        // 断言死亡状态入口存在。
        Assert.That(markDead, Is.Not.Null);
        // 断言玩家初始存活。
        Assert.That((bool)isAlive.GetValue(model), Is.True);
        // 标记玩家死亡。
        markDead.Invoke(model, null);
        // 断言玩家不再存活。
        Assert.That((bool)isAlive.GetValue(model), Is.False);
        // 清理测试物体。
        Object.DestroyImmediate(player);
    }
}
