// 引入 NUnit 断言工具。
using NUnit.Framework;
// 引入 Unity 场景组件基类。
using UnityEngine;

// 定义测试房重置组件的 PlayMode 测试。
public class TestRoomResetTests
{
    // 验证测试房重置组件可被添加到场景物体。
    [Test]
    public void TestRoomReset_CanBeAddedToGameObject()
    {
        // 创建隔离的测试物体。
        GameObject testObject = new GameObject("TestRoomResetTest");
        // 添加预期的重置组件。
        TestRoomReset reset = testObject.AddComponent<TestRoomReset>();
        // 断言组件成功创建。
        Assert.That(reset, Is.Not.Null);
        // 清理测试物体。
        Object.DestroyImmediate(testObject);
    }
}
