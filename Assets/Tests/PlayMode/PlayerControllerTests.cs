/*
 * 验证玩家物理移动启用渲染插值，避免摄像机跟随时出现物理帧抖动。
 */
using NUnit.Framework;
using UnityEngine;

// 定义玩家控制器的 PlayMode 测试。
public sealed class PlayerControllerTests
{
    // 验证控制器初始化后会启用刚体插值。
    [Test]
    public void PlayerController_Awake_EnablesRigidbodyInterpolation()
    {
        // 创建隔离的玩家测试物体。
        GameObject playerObject = new GameObject("PlayerControllerInterpolationTest");
        // 添加玩家移动所需的二维刚体。
        Rigidbody2D body = playerObject.AddComponent<Rigidbody2D>();
        // 添加玩家控制器要求的模型组件。
        playerObject.AddComponent<PlayerModel>();
        // 添加受测玩家控制器以执行初始化。
        playerObject.AddComponent<PlayerController>();
        // 断言刚体使用渲染插值。
        Assert.That(body.interpolation, Is.EqualTo(RigidbodyInterpolation2D.Interpolate));
        // 清理临时玩家测试物体。
        UnityEngine.Object.DestroyImmediate(playerObject);
    }
}
