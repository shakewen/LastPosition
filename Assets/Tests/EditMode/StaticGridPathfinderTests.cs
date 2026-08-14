// 引入集合接口以读取寻路结果。
using System.Collections;
// 引入反射类型以先验证尚未实现的寻路接口。
using System.Reflection;
// 引入 NUnit 断言工具。
using NUnit.Framework;
// 引入 Unity 二维物理和坐标类型。
using UnityEngine;

// 定义静态网格寻路器的 EditMode 测试。
public class StaticGridPathfinderTests
{
    // 验证路径会绕开固定 L 形路障且保留起点和终点。
    [Test]
    public void FindPath_RoutesAroundLShapedObstacle()
    {
        // 创建受测寻路器。
        Component pathfinder = CreatePathfinder();
        // 创建构成 L 形的竖直路障。
        GameObject verticalObstacle = CreateBox("VerticalObstacle", "Obstacle", new Vector2(-100f, -100f), new Vector2(1f, 5f));
        // 创建构成 L 形的水平路障。
        GameObject horizontalObstacle = CreateBox("HorizontalObstacle", "Obstacle", new Vector2(-98.5f, -102f), new Vector2(4f, 1f));
        // 同步物理世界以让路障可被采样。
        Physics2D.SyncTransforms();
        // 重建仅基于 Obstacle 层的静态网格。
        pathfinder.GetType().GetMethod("Rebuild").Invoke(pathfinder, null);
        // 从路障左侧向右侧请求路径。
        IList path = FindPath(pathfinder, new Vector2(-103f, -100f), new Vector2(-97f, -100f));
        // 断言路径确实存在。
        Assert.That(path, Is.Not.Null);
        // 断言路径包含绕行所需的多个节点。
        Assert.That(path.Count, Is.GreaterThan(2));
        // 断言第一个节点接近请求的起点。
        Assert.That(Vector2.Distance((Vector2)path[0], new Vector2(-103f, -100f)), Is.LessThan(1f));
        // 断言最后一个节点接近请求的终点。
        Assert.That(Vector2.Distance((Vector2)path[path.Count - 1], new Vector2(-97f, -100f)), Is.LessThan(1f));
        // 断言所有路径节点均未落在路障碰撞体内。
        AssertPathAvoidsObstacle(path);
        // 清理临时路障。
        Object.DestroyImmediate(horizontalObstacle);
        // 清理临时路障。
        Object.DestroyImmediate(verticalObstacle);
        // 清理临时寻路器。
        Object.DestroyImmediate(pathfinder.gameObject);
    }

    // 验证 Enemy 层碰撞体不会改变静态路径。
    [Test]
    public void FindPath_IgnoresEnemyLayer()
    {
        // 创建受测寻路器。
        Component pathfinder = CreatePathfinder();
        // 重建没有路障的静态网格。
        pathfinder.GetType().GetMethod("Rebuild").Invoke(pathfinder, null);
        // 记录没有敌人时的基线路径。
        IList baselinePath = FindPath(pathfinder, new Vector2(-103f, -100f), new Vector2(-97f, -100f));
        // 创建恰好位于直线路径上的敌人碰撞体。
        GameObject enemy = CreateBox("OverlappingEnemy", "Enemy", new Vector2(-100f, -100f), Vector2.one);
        // 同步物理世界以让错误的全层查询能够暴露出来。
        Physics2D.SyncTransforms();
        // 重新采样静态网格。
        pathfinder.GetType().GetMethod("Rebuild").Invoke(pathfinder, null);
        // 记录加入敌人后的路径。
        IList pathWithEnemy = FindPath(pathfinder, new Vector2(-103f, -100f), new Vector2(-97f, -100f));
        // 断言加入敌人不会改变路径节点数量。
        Assert.That(pathWithEnemy.Count, Is.EqualTo(baselinePath.Count));
        // 逐点断言加入敌人不会改变静态路径。
        for (int index = 0; index < baselinePath.Count; index++)
        {
            // 断言相同索引处的路径节点保持一致。
            Assert.That((Vector2)pathWithEnemy[index], Is.EqualTo((Vector2)baselinePath[index]));
        }

        // 清理临时敌人。
        Object.DestroyImmediate(enemy);
        // 清理临时寻路器。
        Object.DestroyImmediate(pathfinder.gameObject);
    }

    // 创建并配置测试用的寻路器。
    private static Component CreatePathfinder()
    {
        // 在运行时程序集内查找待实现的寻路器类型。
        System.Type pathfinderType = System.Type.GetType("StaticGridPathfinder, LastPosition.Runtime");
        // 断言寻路器类型存在。
        Assert.That(pathfinderType, Is.Not.Null);
        // 创建独立的测试对象。
        GameObject pathfinderObject = new GameObject("StaticGridPathfinderTest");
        // 添加受测寻路器组件。
        Component pathfinder = pathfinderObject.AddComponent(pathfinderType);
        // 配置网格左下角。
        SetField(pathfinder, "gridOrigin", new Vector2(-104.5f, -104.5f));
        // 配置网格尺寸。
        SetField(pathfinder, "gridSize", new Vector2Int(10, 10));
        // 配置单元尺寸。
        SetField(pathfinder, "cellSize", 1f);
        // 返回已配置的寻路器。
        return pathfinder;
    }

    // 创建指定层和尺寸的临时二维碰撞体。
    private static GameObject CreateBox(string name, string layerName, Vector2 position, Vector2 size)
    {
        // 创建临时对象。
        GameObject boxObject = new GameObject(name);
        // 设置测试所需的层。
        boxObject.layer = LayerMask.NameToLayer(layerName);
        // 设置碰撞体中心位置。
        boxObject.transform.position = position;
        // 添加二维方形碰撞体。
        BoxCollider2D collider = boxObject.AddComponent<BoxCollider2D>();
        // 设置碰撞体尺寸。
        collider.size = size;
        // 返回已配置的临时对象。
        return boxObject;
    }

    // 通过正式寻路接口请求路径。
    private static IList FindPath(Component pathfinder, Vector2 start, Vector2 destination)
    {
        // 查找公开的寻路入口。
        MethodInfo findPath = pathfinder.GetType().GetMethod("FindPath", new[] { typeof(Vector2), typeof(Vector2) });
        // 断言寻路入口存在。
        Assert.That(findPath, Is.Not.Null);
        // 调用寻路入口并转换为列表接口。
        return (IList)findPath.Invoke(pathfinder, new object[] { start, destination });
    }

    // 写入私有 Inspector 字段以配置独立测试网格。
    private static void SetField(Component component, string fieldName, object value)
    {
        // 查找目标私有字段。
        FieldInfo field = component.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言目标字段存在。
        Assert.That(field, Is.Not.Null);
        // 写入测试配置值。
        field.SetValue(component, value);
    }

    // 断言路径节点都未与 Obstacle 层碰撞体重叠。
    private static void AssertPathAvoidsObstacle(IList path)
    {
        // 构建只查询路障层的掩码。
        int obstacleMask = LayerMask.GetMask("Obstacle");
        // 遍历全部路径节点。
        for (int index = 0; index < path.Count; index++)
        {
            // 读取当前路径节点。
            Vector2 point = (Vector2)path[index];
            // 断言当前节点没有落在路障碰撞体内。
            Assert.That(Physics2D.OverlapPoint(point, obstacleMask), Is.Null);
        }
    }
}
