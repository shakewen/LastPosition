/*
 * 验证 TestRoom 摄像机以缓动方式跟随玩家，并保留二维摄像机的深度。
 */
using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 定义摄像机缓动跟随的 PlayMode 测试。
public sealed class CameraFollow2DTests
{
    // 验证已绑定目标时，摄像机向目标移动但不会瞬移，并保持原有 Z 深度。
    [UnityTest]
    public IEnumerator CameraFollow_WithAssignedTarget_MovesSmoothlyAndKeepsDepth()
    {
        // 查找待实现的摄像机跟随运行时类型。
        Type followType = Type.GetType("CameraFollow2D, LastPosition.Runtime");
        // 断言摄像机跟随类型存在。
        Assert.That(followType, Is.Not.Null);
        // 创建隔离的玩家目标物体。
        GameObject targetObject = new GameObject("CameraFollowTargetTest");
        // 将目标放置在摄像机右侧。
        targetObject.transform.position = new Vector3(10f, 0f, 0f);
        // 创建隔离的摄像机物体。
        GameObject cameraObject = new GameObject("CameraFollowCameraTest");
        // 将该物体标记为主摄像机。
        cameraObject.tag = "MainCamera";
        // 添加实际摄像机组件。
        cameraObject.AddComponent<Camera>();
        // 设置二维摄像机的初始位置与深度。
        cameraObject.transform.position = new Vector3(0f, 0f, -10f);
        // 添加受测摄像机跟随组件。
        Component follow = cameraObject.AddComponent(followType);
        // 查找可在 Inspector 绑定的跟随目标字段。
        FieldInfo targetField = followType.GetField("target", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言跟随目标字段存在。
        Assert.That(targetField, Is.Not.Null);
        // 绑定本测试创建的玩家目标。
        targetField.SetValue(follow, targetObject.transform);
        // 等待两帧，让组件执行 LateUpdate 跟随。
        yield return null;
        yield return null;
        // 断言摄像机已向目标移动。
        Assert.That(cameraObject.transform.position.x, Is.GreaterThan(0f));
        // 断言摄像机缓动跟随而非单帧瞬移到目标。
        Assert.That(cameraObject.transform.position.x, Is.LessThan(targetObject.transform.position.x));
        // 断言二维摄像机保持原有深度。
        Assert.That(cameraObject.transform.position.z, Is.EqualTo(-10f));
        // 清理临时摄像机物体。
        UnityEngine.Object.DestroyImmediate(cameraObject);
        // 清理临时玩家目标物体。
        UnityEngine.Object.DestroyImmediate(targetObject);
    }
}
