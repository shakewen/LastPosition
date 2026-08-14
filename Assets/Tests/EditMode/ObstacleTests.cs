// 引入反射类型以先验证尚未实现的路障接口。
using System.Reflection;
// 引入 NUnit 断言工具。
using NUnit.Framework;
// 引入 Unity 二维物理和对象类型。
using UnityEngine;

// 定义路障破坏规则的 EditMode 测试。
public class ObstacleTests
{
    // 验证不可破坏路障拒绝冲撞破坏请求。
    [Test]
    public void TryDestroyByCharge_WhenIndestructible_RetainsCollider()
    {
        // 创建临时路障对象。
        GameObject obstacleObject = new GameObject("IndestructibleObstacleTest");
        // 添加二维碰撞体。
        BoxCollider2D collider = obstacleObject.AddComponent<BoxCollider2D>();
        // 查找待实现的路障类型。
        System.Type obstacleType = System.Type.GetType("Obstacle, LastPosition.Runtime");
        // 断言路障类型存在。
        Assert.That(obstacleType, Is.Not.Null);
        // 添加受测路障组件。
        Component obstacle = obstacleObject.AddComponent(obstacleType);
        // 配置为不可破坏路障。
        SetField(obstacle, "isBreakable", false);
        // 查找冲撞破坏入口。
        MethodInfo tryDestroyByCharge = obstacleType.GetMethod("TryDestroyByCharge");
        // 断言冲撞破坏入口存在。
        Assert.That(tryDestroyByCharge, Is.Not.Null);
        // 发起一次冲撞破坏请求。
        bool destroyed = (bool)tryDestroyByCharge.Invoke(obstacle, null);
        // 断言不可破坏路障拒绝请求。
        Assert.That(destroyed, Is.False);
        // 断言不可破坏路障仍保留碰撞体。
        Assert.That(collider.enabled, Is.True);
        // 清理临时路障对象。
        Object.DestroyImmediate(obstacleObject);
    }

    // 验证可破坏路障禁用碰撞体并重建静态网格。
    [Test]
    public void TryDestroyByCharge_WhenBreakable_RebuildsStaticGrid()
    {
        // 创建临时寻路器对象。
        GameObject pathfinderObject = new GameObject("ObstaclePathfinderTest");
        // 添加静态寻路器。
        StaticGridPathfinder pathfinder = pathfinderObject.AddComponent<StaticGridPathfinder>();
        // 配置远离 TestRoom 内容的测试网格原点。
        SetField(pathfinder, "gridOrigin", new Vector2(-102.5f, -100.5f));
        // 配置一条只有单行的测试通道。
        SetField(pathfinder, "gridSize", new Vector2Int(5, 1));
        // 配置测试网格单元尺寸。
        SetField(pathfinder, "cellSize", 1f);
        // 创建临时可破坏路障对象。
        GameObject obstacleObject = new GameObject("BreakableObstacleTest");
        // 设置路障层。
        obstacleObject.layer = LayerMask.NameToLayer("Obstacle");
        // 放置在通道中央。
        obstacleObject.transform.position = new Vector2(-100f, -100f);
        // 添加阻塞通道的碰撞体。
        BoxCollider2D collider = obstacleObject.AddComponent<BoxCollider2D>();
        // 设置碰撞体为一个完整单元。
        collider.size = Vector2.one;
        // 查找待实现的路障类型。
        System.Type obstacleType = System.Type.GetType("Obstacle, LastPosition.Runtime");
        // 断言路障类型存在。
        Assert.That(obstacleType, Is.Not.Null);
        // 添加待实现的路障组件。
        Component obstacle = obstacleObject.AddComponent(obstacleType);
        // 配置为可破坏路障。
        SetField(obstacle, "isBreakable", true);
        // 注入测试寻路器。
        SetField(obstacle, "pathfinder", pathfinder);
        // 同步碰撞体位置。
        Physics2D.SyncTransforms();
        // 建立包含路障的静态网格。
        pathfinder.Rebuild();
        // 断言路障存在时路径被阻断。
        Assert.That(pathfinder.FindPath(new Vector2(-102f, -100f), new Vector2(-98f, -100f)), Is.Empty);
        // 调用冲撞破坏入口。
        bool destroyed = (bool)obstacleType.GetMethod("TryDestroyByCharge").Invoke(obstacle, null);
        // 断言可破坏路障接受请求。
        Assert.That(destroyed, Is.True);
        // 断言路障对象已被永久销毁。
        Assert.That(obstacleObject == null, Is.True);
        // 断言重建后通道恢复可通行。
        Assert.That(pathfinder.FindPath(new Vector2(-102f, -100f), new Vector2(-98f, -100f)).Count, Is.GreaterThan(0));
        // 清理可能尚未延迟销毁的路障对象。
        if (obstacleObject != null)
        {
            // 立即清理临时路障对象。
            Object.DestroyImmediate(obstacleObject);
        }

        // 清理临时寻路器对象。
        Object.DestroyImmediate(pathfinderObject);
    }

    // 写入私有 Inspector 字段以配置独立测试对象。
    private static void SetField(object component, string fieldName, object value)
    {
        // 查找目标私有字段。
        FieldInfo field = component.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言目标字段存在。
        Assert.That(field, Is.Not.Null);
        // 写入测试配置值。
        field.SetValue(component, value);
    }
}
