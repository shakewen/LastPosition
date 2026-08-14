/*
 * 验证普通远程敌人弹体的最小命中与销毁规则。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// 定义敌人远程弹体的 PlayMode 测试。
public class EnemyPrototypeTests
{
    // 每个测试开始前清理上一轮失败可能遗留的临时对象。
    [SetUp]
    public void SetUp()
    {
        // 清理名称明确的测试临时对象。
        DestroyTestObjects();
    }

    // 验证敌人控制器会将自身刚体设为不受玩家碰撞推动的 Kinematic。
    [Test]
    public void EnemyController_Awake_ConfiguresRigidbodyAsKinematic()
    {
        // 创建隔离的敌人测试物体。
        GameObject enemyObject = new GameObject("EnemyKinematicBodyTest");
        // 添加敌人碰撞所需的二维刚体。
        Rigidbody2D body = enemyObject.AddComponent<Rigidbody2D>();
        // 添加敌人控制器以执行初始化。
        enemyObject.AddComponent<EnemyController>();
        // 断言敌人不会因动态玩家碰撞而接受物理解算位移。
        Assert.That(body.bodyType, Is.EqualTo(RigidbodyType2D.Kinematic));
        // 清理临时敌人测试物体。
        UnityEngine.Object.DestroyImmediate(enemyObject);
    }

    // 每个测试结束后清理临时对象，确保失败不会污染后续用例。
    [TearDown]
    public void TearDown()
    {
        // 清理名称明确的测试临时对象。
        DestroyTestObjects();
    }

    // 验证 Prefab 未序列化场景玩家时，会在运行时按 Player 标签自动绑定。
    [Test]
    public void EnemyController_TickWithoutSerializedPlayer_BindsTaggedScenePlayer()
    {
        // 查找敌人控制器类型。
        Type controllerType = Type.GetType("EnemyController, LastPosition.Runtime");
        // 断言敌人控制器类型存在。
        Assert.That(controllerType, Is.Not.Null);
        // 创建带 Player 标签的场景玩家。
        GameObject playerObject = new GameObject("EnemyAutoBindPlayerTest");
        // 指定项目现有的玩家标签。
        playerObject.tag = "Player";
        // 创建远程敌人所需的 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 创建未写入玩家引用的敌人对象。
        GameObject enemyObject = new GameObject("EnemyAutoBindControllerTest");
        // 添加敌人控制器。
        Component controller = enemyObject.AddComponent(controllerType);
        // 写入执行 Tick 所需的 Profile。
        SetPrivateField(controller, "profile", profile);
        // 查找确定性状态推进入口。
        MethodInfo tick = controllerType.GetMethod("Tick", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言推进入口存在。
        Assert.That(tick, Is.Not.Null);
        // 推进一次以触发运行时目标解析。
        tick.Invoke(controller, new object[] { 0f });
        // 读取敌人当前绑定的玩家字段。
        FieldInfo playerField = controllerType.GetField("player", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言玩家字段存在。
        Assert.That(playerField, Is.Not.Null);
        // 断言自动绑定到带 Player 标签的场景玩家。
        Assert.That(playerField.GetValue(controller), Is.EqualTo(playerObject.transform));
        // 清理敌人对象。
        UnityEngine.Object.DestroyImmediate(enemyObject);
        // 清理 Profile。
        UnityEngine.Object.DestroyImmediate(profile);
        // 清理玩家对象。
        UnityEngine.Object.DestroyImmediate(playerObject);
    }

    // 验证近战不会选择自身无法通过的一格宽通道。
    [Test]
    public void MeleeEnemy_TickInTooNarrowPassage_DoesNotChooseWallRammingPath()
    {
        // 查找敌人控制器类型。
        Type controllerType = Type.GetType("EnemyController, LastPosition.Runtime");
        // 断言敌人控制器类型存在。
        Assert.That(controllerType, Is.Not.Null);
        // 创建测试静态寻路器对象。
        GameObject navigationObject = new GameObject("MeleeEnemyClearanceNavigationTest");
        // 添加静态网格寻路组件。
        StaticGridPathfinder pathfinder = navigationObject.AddComponent<StaticGridPathfinder>();
        // 设置测试网格原点。
        SetPrivateField(pathfinder, "gridOrigin", new Vector2(-104.5f, -104.5f));
        // 设置覆盖绕行区域的十乘十网格。
        SetPrivateField(pathfinder, "gridSize", new Vector2Int(10, 10));
        // 设置一单位网格尺寸。
        SetPrivateField(pathfinder, "cellSize", 1f);
        // 创建通道上方的静态路障。
        GameObject upperObstacleObject = new GameObject("MeleeEnemyClearanceUpperObstacleTest");
        // 设置上方路障层。
        upperObstacleObject.layer = LayerMask.NameToLayer("Obstacle");
        // 将上方路障铺满测试网格宽度。
        upperObstacleObject.transform.position = new Vector3(-100f, -99f, 0f);
        // 添加横跨测试区域的一单位高碰撞体。
        upperObstacleObject.AddComponent<BoxCollider2D>().size = new Vector2(10f, 1f);
        // 创建通道下方的静态路障。
        GameObject lowerObstacleObject = new GameObject("MeleeEnemyClearanceLowerObstacleTest");
        // 设置下方路障层。
        lowerObstacleObject.layer = LayerMask.NameToLayer("Obstacle");
        // 将下方路障铺满测试网格宽度。
        lowerObstacleObject.transform.position = new Vector3(-100f, -101f, 0f);
        // 添加横跨测试区域的一单位高碰撞体。
        lowerObstacleObject.AddComponent<BoxCollider2D>().size = new Vector2(10f, 1f);
        // 同步本帧创建的碰撞体。
        Physics2D.SyncTransforms();
        // 重建静态路障网格。
        pathfinder.Rebuild();
        // 查找支持敌人碰撞半径的路径查询入口。
        MethodInfo findPathWithClearance = typeof(StaticGridPathfinder).GetMethod("FindPath", new[] { typeof(Vector2), typeof(Vector2), typeof(float) });
        // 断言静态 A* 提供碰撞半径感知的查询。
        Assert.That(findPathWithClearance, Is.Not.Null);
        // 查询半径半单位敌人通过一格宽通道的路径。
        System.Collections.Generic.List<Vector2> clearancePath = findPathWithClearance.Invoke(pathfinder, new object[] { new Vector2(-103f, -100f), new Vector2(-97f, -100f), 0.5f }) as System.Collections.Generic.List<Vector2>;
        // 断言该通道没有足够身体净空。
        Assert.That(clearancePath, Is.Empty);
        // 创建处于感应范围内的玩家目标。
        GameObject playerObject = new GameObject("MeleeEnemyClearanceTargetTest");
        // 将玩家放在路障另一侧。
        playerObject.transform.position = new Vector3(-97f, -100f, 0f);
        // 创建近战测试 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 设置为普通近战类型。
        SetPrivateField(profile, "enemyType", EnemyType.Melee);
        // 设置足够大的感应距离。
        SetPrivateField(profile, "sensingRange", 8f);
        // 设置极短冲刺距离以强制使用追击路径。
        SetPrivateField(profile, "dashDistance", 0.1f);
        // 创建受测近战敌人。
        GameObject enemyObject = new GameObject("MeleeEnemyClearanceControllerTest");
        // 将敌人放在路障左侧。
        enemyObject.transform.position = new Vector3(-103f, -100f, 0f);
        // 添加半径半单位的碰撞体模拟实际占用宽度。
        enemyObject.AddComponent<CircleCollider2D>().radius = 0.5f;
        // 添加敌人控制器。
        Component controller = enemyObject.AddComponent(controllerType);
        // 写入近战 Profile。
        SetPrivateField(controller, "profile", profile);
        // 写入玩家目标。
        SetPrivateField(controller, "player", playerObject.transform);
        // 写入本用例创建的静态寻路器，避免读取其他已加载场景对象。
        SetPrivateField(controller, "pathfinder", pathfinder);
        // 查找确定性状态推进入口。
        MethodInfo tick = controllerType.GetMethod("Tick", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言推进入口存在。
        Assert.That(tick, Is.Not.Null);
        // 推进一次以生成近战当前追击路径。
        tick.Invoke(controller, new object[] { 0f });
        // 读取近战当前路径字段。
        FieldInfo pathField = controllerType.GetField("meleePath", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言路径字段存在。
        Assert.That(pathField, Is.Not.Null);
        // 读取已经按敌人碰撞体生成的路径。
        System.Collections.Generic.List<Vector2> meleePath = pathField.GetValue(controller) as System.Collections.Generic.List<Vector2>;
        // 断言近战已得到寻路结果。
        Assert.That(meleePath, Is.Not.Null);
        // 断言半径半单位的近战不会把一格宽通道当作可走路径。
        Assert.That(meleePath, Is.Empty);
        // 清理敌人对象。
        UnityEngine.Object.DestroyImmediate(enemyObject);
        // 清理 Profile。
        UnityEngine.Object.DestroyImmediate(profile);
        // 清理玩家对象。
        UnityEngine.Object.DestroyImmediate(playerObject);
        // 清理上方路障对象。
        UnityEngine.Object.DestroyImmediate(upperObstacleObject);
        // 清理下方路障对象。
        UnityEngine.Object.DestroyImmediate(lowerObstacleObject);
        // 清理静态寻路器。
        UnityEngine.Object.DestroyImmediate(navigationObject);
    }

    // 验证弹体命中路障时销毁且不会伤害玩家。
    [Test]
    public void EnemyProjectile_HandleImpactWithObstacle_DestroysWithoutDamagingPlayer()
    {
        // 查找待实现的敌人弹体类型。
        Type projectileType = Type.GetType("EnemyProjectile, LastPosition.Runtime");
        // 断言敌人弹体类型存在。
        Assert.That(projectileType, Is.Not.Null);
        // 创建用于承受伤害的玩家对象。
        GameObject playerObject = new GameObject("EnemyProjectilePlayerTest");
        // 添加玩家生命组件。
        PlayerHealth playerHealth = PlayerHealthTestFactory.AddConfigured(playerObject);
        // 添加玩家碰撞体供弹体识别。
        Collider2D playerCollider = playerObject.AddComponent<CircleCollider2D>();
        // 创建带碰撞体的路障对象。
        GameObject obstacleObject = new GameObject("EnemyProjectileObstacleTest");
        // 添加路障组件。
        obstacleObject.AddComponent<Obstacle>();
        // 添加路障碰撞体。
        Collider2D obstacleCollider = obstacleObject.AddComponent<BoxCollider2D>();
        // 创建受测敌人弹体对象。
        GameObject projectileObject = new GameObject("EnemyProjectileObstacleImpactTest");
        // 添加受测敌人弹体组件。
        Component projectile = projectileObject.AddComponent(projectileType);
        // 查找弹体碰撞处理入口。
        MethodInfo handleImpact = projectileType.GetMethod("HandleImpact", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言碰撞处理入口存在。
        Assert.That(handleImpact, Is.Not.Null);
        // 将路障碰撞传入弹体。
        bool wasDestroyed = (bool)handleImpact.Invoke(projectile, new object[] { obstacleCollider });
        // 断言路障命中会处理并销毁弹体。
        Assert.That(wasDestroyed, Is.True);
        // 断言路障命中不会改变玩家生命。
        Assert.That(playerHealth.CurrentHealth, Is.EqualTo(playerHealth.MaxHealth));
        // 清理临时弹体对象。
        UnityEngine.Object.DestroyImmediate(projectileObject);
        // 清理临时路障对象。
        UnityEngine.Object.DestroyImmediate(obstacleObject);
        // 清理临时玩家对象。
        UnityEngine.Object.DestroyImmediate(playerObject);
    }

    // 验证弹体命中玩家时只结算一次真实伤害。
    [Test]
    public void EnemyProjectile_HandleImpactWithPlayer_DamagesOnlyOnce()
    {
        // 查找待实现的敌人弹体类型。
        Type projectileType = Type.GetType("EnemyProjectile, LastPosition.Runtime");
        // 断言敌人弹体类型存在。
        Assert.That(projectileType, Is.Not.Null);
        // 创建用于承受伤害的玩家对象。
        GameObject playerObject = new GameObject("EnemyProjectileDamagePlayerTest");
        // 添加玩家生命组件。
        PlayerHealth playerHealth = PlayerHealthTestFactory.AddConfigured(playerObject);
        // 添加玩家碰撞体供弹体识别。
        Collider2D playerCollider = playerObject.AddComponent<CircleCollider2D>();
        // 创建受测敌人弹体对象。
        GameObject projectileObject = new GameObject("EnemyProjectilePlayerImpactTest");
        // 添加受测敌人弹体组件。
        Component projectile = projectileObject.AddComponent(projectileType);
        // 查找弹体碰撞处理入口。
        MethodInfo handleImpact = projectileType.GetMethod("HandleImpact", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言碰撞处理入口存在。
        Assert.That(handleImpact, Is.Not.Null);
        // 将敌人弹体伤害设置为十点。
        FieldInfo damage = projectileType.GetField("damage", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言弹体伤害字段存在。
        Assert.That(damage, Is.Not.Null);
        // 写入测试需要的伤害值。
        damage.SetValue(projectile, 10);
        // 首次传入玩家碰撞。
        bool firstImpact = (bool)handleImpact.Invoke(projectile, new object[] { playerCollider });
        // 第二次传入同一玩家碰撞。
        bool secondImpact = (bool)handleImpact.Invoke(projectile, new object[] { playerCollider });
        // 断言首次命中已处理。
        Assert.That(firstImpact, Is.True);
        // 断言重复命中不会再次处理。
        Assert.That(secondImpact, Is.False);
        // 断言玩家只损失一次伤害。
        Assert.That(playerHealth.CurrentHealth, Is.EqualTo(playerHealth.MaxHealth - 10));
        // 清理临时弹体对象。
        UnityEngine.Object.DestroyImmediate(projectileObject);
        // 清理临时玩家对象。
        UnityEngine.Object.DestroyImmediate(playerObject);
    }

    // 验证远程敌人完成前摇后只发射一枚弹体，冷却内不重复发射。
    [Test]
    public void RangedEnemy_TickAfterWindup_SpawnsOneProjectileAndStartsCooldown()
    {
        // 查找待实现的敌人控制器类型。
        Type controllerType = Type.GetType("EnemyController, LastPosition.Runtime");
        // 查找敌人弹体类型。
        Type projectileType = Type.GetType("EnemyProjectile, LastPosition.Runtime");
        // 断言敌人控制器类型存在。
        Assert.That(controllerType, Is.Not.Null);
        // 断言敌人弹体类型存在。
        Assert.That(projectileType, Is.Not.Null);
        // 创建玩家目标对象。
        GameObject playerObject = new GameObject("RangedEnemyTargetTest");
        // 将玩家放在敌人感应范围内。
        playerObject.transform.position = Vector3.right;
        // 创建测试 Profile 资产。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 将攻击前摇设为半秒。
        SetPrivateField(profile, "attackWindupDuration", 0.5f);
        // 将攻击冷却设为一秒。
        SetPrivateField(profile, "attackCooldown", 1f);
        // 创建敌人对象。
        GameObject enemyObject = new GameObject("RangedEnemyControllerTest");
        // 添加受测敌人控制器。
        Component controller = enemyObject.AddComponent(controllerType);
        // 创建敌人弹体模板。
        GameObject projectileTemplate = new GameObject("RangedEnemyProjectileTemplate");
        // 添加敌人弹体组件。
        Component projectilePrefab = projectileTemplate.AddComponent(projectileType);
        // 写入敌人 Profile 引用。
        SetPrivateField(controller, "profile", profile);
        // 写入玩家目标引用。
        SetPrivateField(controller, "player", playerObject.transform);
        // 写入敌人弹体模板引用。
        SetPrivateField(controller, "projectilePrefab", projectilePrefab);
        // 查找确定性推进入口。
        MethodInfo tick = controllerType.GetMethod("Tick", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言推进入口存在。
        Assert.That(tick, Is.Not.Null);
        // 记录生成前的弹体数量。
        int projectileCountBefore = UnityEngine.Object.FindObjectsOfType(projectileType).Length;
        // 推进前半段前摇。
        tick.Invoke(controller, new object[] { 0.25f });
        // 断言前摇未结束时没有生成弹体。
        Assert.That(UnityEngine.Object.FindObjectsOfType(projectileType).Length, Is.EqualTo(projectileCountBefore));
        // 推进后半段前摇。
        tick.Invoke(controller, new object[] { 0.25f });
        // 断言前摇结束时只生成一枚弹体。
        Assert.That(UnityEngine.Object.FindObjectsOfType(projectileType).Length, Is.EqualTo(projectileCountBefore + 1));
        // 在冷却内继续推进。
        tick.Invoke(controller, new object[] { 0.5f });
        // 断言冷却内不会重复生成弹体。
        Assert.That(UnityEngine.Object.FindObjectsOfType(projectileType).Length, Is.EqualTo(projectileCountBefore + 1));
        // 清理运行时生成的弹体实例。
        DestroyProjectileInstances(projectileType, projectilePrefab);
        // 清理弹体模板。
        UnityEngine.Object.DestroyImmediate(projectileTemplate);
        // 清理敌人对象。
        UnityEngine.Object.DestroyImmediate(enemyObject);
        // 清理 Profile 资产。
        UnityEngine.Object.DestroyImmediate(profile);
        // 清理玩家目标对象。
        UnityEngine.Object.DestroyImmediate(playerObject);
    }

    // 验证远程敌人前摇期间变红，并在发射后恢复原本颜色。
    [Test]
    public void RangedEnemy_TickDuringWindup_TintsSpriteAndRestoresBaseColorWhenShot()
    {
        // 查找待实现的敌人控制器类型。
        Type controllerType = Type.GetType("EnemyController, LastPosition.Runtime");
        // 查找敌人弹体类型。
        Type projectileType = Type.GetType("EnemyProjectile, LastPosition.Runtime");
        // 断言敌人控制器类型存在。
        Assert.That(controllerType, Is.Not.Null);
        // 断言敌人弹体类型存在。
        Assert.That(projectileType, Is.Not.Null);
        // 创建感应范围内的玩家目标。
        GameObject playerObject = new GameObject("RangedEnemyWindupTargetTest");
        // 将玩家放在敌人右侧。
        playerObject.transform.position = Vector3.right;
        // 创建远程敌人测试 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 设置半秒前摇。
        SetPrivateField(profile, "attackWindupDuration", 0.5f);
        // 设置一秒冷却。
        SetPrivateField(profile, "attackCooldown", 1f);
        // 创建受测远程敌人。
        GameObject enemyObject = new GameObject("RangedEnemyWindupVisualTest");
        // 添加敌人控制器。
        Component controller = enemyObject.AddComponent(controllerType);
        // 添加灰盒视觉组件。
        SpriteRenderer spriteRenderer = enemyObject.AddComponent<SpriteRenderer>();
        // 设置可识别的原始颜色。
        Color baseColor = new Color(0.2f, 0.4f, 0.6f, 1f);
        // 写入原始颜色。
        spriteRenderer.color = baseColor;
        // 创建弹体模板。
        GameObject projectileTemplate = new GameObject("RangedEnemyWindupProjectileTemplate");
        // 添加敌人弹体组件。
        Component projectilePrefab = projectileTemplate.AddComponent(projectileType);
        // 写入敌人 Profile。
        SetPrivateField(controller, "profile", profile);
        // 写入玩家目标。
        SetPrivateField(controller, "player", playerObject.transform);
        // 写入弹体模板。
        SetPrivateField(controller, "projectilePrefab", projectilePrefab);
        // 查找确定性状态推进入口。
        MethodInfo tick = controllerType.GetMethod("Tick", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言推进入口存在。
        Assert.That(tick, Is.Not.Null);
        // 推进到前摇中途。
        tick.Invoke(controller, new object[] { 0.25f });
        // 断言前摇具有明确的红色提示。
        Assert.That(spriteRenderer.color, Is.EqualTo(Color.red));
        // 推进到发射时刻。
        tick.Invoke(controller, new object[] { 0.25f });
        // 断言发射后恢复基础颜色。
        Assert.That(spriteRenderer.color, Is.EqualTo(baseColor));
        // 清理运行时生成的弹体实例。
        DestroyProjectileInstances(projectileType, projectilePrefab);
        // 清理弹体模板。
        UnityEngine.Object.DestroyImmediate(projectileTemplate);
        // 清理敌人。
        UnityEngine.Object.DestroyImmediate(enemyObject);
        // 清理 Profile。
        UnityEngine.Object.DestroyImmediate(profile);
        // 清理玩家。
        UnityEngine.Object.DestroyImmediate(playerObject);
    }

    // 验证近战完成前摇后沿锁定位置冲刺，期间不跟随玩家转向。
    [Test]
    public void MeleeEnemy_TickAfterWindup_DashesTowardLockedPosition()
    {
        // 查找待实现的敌人控制器类型。
        Type controllerType = Type.GetType("EnemyController, LastPosition.Runtime");
        // 断言敌人控制器类型存在。
        Assert.That(controllerType, Is.Not.Null);
        // 创建近战的玩家目标。
        GameObject playerObject = new GameObject("MeleeEnemyDashTargetTest");
        // 将初始目标放在敌人右侧。
        playerObject.transform.position = Vector3.right;
        // 创建近战测试 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 设为普通近战类型。
        SetPrivateField(profile, "enemyType", EnemyType.Melee);
        // 设置半秒攻击前摇。
        SetPrivateField(profile, "attackWindupDuration", 0.5f);
        // 设置足够大的感应距离。
        SetPrivateField(profile, "sensingRange", 5f);
        // 设置三单位冲刺距离。
        SetPrivateField(profile, "dashDistance", 3f);
        // 设置每秒四单位的冲刺速度。
        SetPrivateField(profile, "dashSpeed", 4f);
        // 创建受测近战敌人。
        GameObject enemyObject = new GameObject("MeleeEnemyDashControllerTest");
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
        // 推进前半段前摇。
        tick.Invoke(controller, new object[] { 0.25f });
        // 在发起冲刺前将玩家移到右上方。
        playerObject.transform.position = new Vector3(1f, 1f, 0f);
        // 推进后半段前摇以锁定初始方向。
        tick.Invoke(controller, new object[] { 0.25f });
        // 在冲刺中再次移动玩家。
        playerObject.transform.position = new Vector3(1f, -1f, 0f);
        // 推进四分之一秒冲刺。
        tick.Invoke(controller, new object[] { 0.25f });
        // 断言敌人沿原始右方移动。
        Assert.That(enemyObject.transform.position.x, Is.GreaterThan(0f));
        // 断言敌人没有转向新的玩家位置。
        Assert.That(enemyObject.transform.position.y, Is.EqualTo(0f).Within(0.001f));
        // 清理敌人对象。
        UnityEngine.Object.DestroyImmediate(enemyObject);
        // 清理 Profile。
        UnityEngine.Object.DestroyImmediate(profile);
        // 清理玩家对象。
        UnityEngine.Object.DestroyImmediate(playerObject);
    }

    // 验证近战感应到被路障遮挡的玩家后沿静态网格绕行。
    [Test]
    public void MeleeEnemy_TickWithObstacleInPath_MovesAlongStaticGridDetour()
    {
        // 查找敌人控制器类型。
        Type controllerType = Type.GetType("EnemyController, LastPosition.Runtime");
        // 断言敌人控制器类型存在。
        Assert.That(controllerType, Is.Not.Null);
        // 创建测试静态寻路器对象。
        GameObject navigationObject = new GameObject("MeleeEnemyNavigationTest");
        // 添加静态网格寻路组件。
        StaticGridPathfinder pathfinder = navigationObject.AddComponent<StaticGridPathfinder>();
        // 设置测试网格原点。
        SetPrivateField(pathfinder, "gridOrigin", new Vector2(-104.5f, -104.5f));
        // 设置覆盖起点与终点的十乘十测试网格。
        SetPrivateField(pathfinder, "gridSize", new Vector2Int(10, 10));
        // 设置一单位网格尺寸。
        SetPrivateField(pathfinder, "cellSize", 1f);
        // 创建阻挡直线路径的路障。
        GameObject obstacleObject = new GameObject("MeleeEnemyDetourObstacleTest");
        // 将路障放到 Obstacle 层。
        obstacleObject.layer = LayerMask.NameToLayer("Obstacle");
        // 将路障放在起点与目标之间。
        obstacleObject.transform.position = new Vector3(-100f, -100f, 0f);
        // 添加路障标记组件。
        obstacleObject.AddComponent<Obstacle>();
        // 添加占据一格的路障碰撞体。
        BoxCollider2D obstacleCollider = obstacleObject.AddComponent<BoxCollider2D>();
        // 设置路障碰撞体为一单位大小。
        obstacleCollider.size = Vector2.one;
        // 同步本帧写入的碰撞体位置。
        Physics2D.SyncTransforms();
        // 采样带路障的静态网格。
        pathfinder.Rebuild();
        // 创建感应范围内的玩家目标。
        GameObject playerObject = new GameObject("MeleeEnemyDetourTargetTest");
        // 将玩家放在路障另一侧。
        playerObject.transform.position = new Vector3(-97f, -100f, 0f);
        // 创建近战测试 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 设为普通近战类型。
        SetPrivateField(profile, "enemyType", EnemyType.Melee);
        // 设置覆盖六单位目标距离的感应范围。
        SetPrivateField(profile, "sensingRange", 8f);
        // 设置低于目标距离的冲刺距离以强制追击。
        SetPrivateField(profile, "dashDistance", 0.1f);
        // 设置每秒两单位的追击速度。
        SetPrivateField(profile, "moveSpeed", 2f);
        // 设置短重寻路间隔。
        SetPrivateField(profile, "pathRepathInterval", 0.01f);
        // 创建受测近战敌人。
        GameObject enemyObject = new GameObject("MeleeEnemyDetourControllerTest");
        // 将敌人放在路障左侧。
        enemyObject.transform.position = new Vector3(-103f, -100f, 0f);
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
        // 直接读取测试网格给出的路径。
        System.Collections.Generic.List<Vector2> detourPath = pathfinder.FindPath(enemyObject.transform.position, playerObject.transform.position);
        // 断言测试网格确实提供偏离直线路径的绕行节点。
        Assert.That(detourPath.Exists(point => Mathf.Abs(point.y + 100f) > 0.01f), Is.True);
        // 多次推进以经过路径的第一个绕行点。
        for (int index = 0; index < 5; index++)
        {
            // 推进四分之一秒追击。
            tick.Invoke(controller, new object[] { 0.25f });
        }

        // 断言近战已离开被路障占据的直线高度。
        Assert.That(enemyObject.transform.position.y, Is.Not.EqualTo(-100f).Within(0.01f));
        // 断言近战没有进入路障碰撞范围。
        Assert.That(obstacleObject.GetComponent<BoxCollider2D>().OverlapPoint(enemyObject.transform.position), Is.False);
        // 清理敌人对象。
        UnityEngine.Object.DestroyImmediate(enemyObject);
        // 清理 Profile。
        UnityEngine.Object.DestroyImmediate(profile);
        // 清理玩家。
        UnityEngine.Object.DestroyImmediate(playerObject);
        // 清理路障。
        UnityEngine.Object.DestroyImmediate(obstacleObject);
        // 清理静态寻路器。
        UnityEngine.Object.DestroyImmediate(navigationObject);
    }

    // 验证近战失去目标后先沿静态网格前往最后一次感应位置。
    [Test]
    public void MeleeEnemy_TargetLeavesSensingRange_MovesToLastSensedPosition()
    {
        // 查找敌人控制器类型。
        Type controllerType = Type.GetType("EnemyController, LastPosition.Runtime");
        // 断言敌人控制器类型存在。
        Assert.That(controllerType, Is.Not.Null);
        // 创建测试静态寻路器对象。
        GameObject navigationObject = new GameObject("MeleeEnemyLastKnownNavigationTest");
        // 添加静态网格寻路组件。
        StaticGridPathfinder pathfinder = navigationObject.AddComponent<StaticGridPathfinder>();
        // 设置测试网格原点。
        SetPrivateField(pathfinder, "gridOrigin", new Vector2(-104.5f, -104.5f));
        // 设置覆盖测试坐标的十乘十网格。
        SetPrivateField(pathfinder, "gridSize", new Vector2Int(10, 10));
        // 设置一单位网格尺寸。
        SetPrivateField(pathfinder, "cellSize", 1f);
        // 重建无路障的测试网格。
        pathfinder.Rebuild();
        // 创建起初位于感应范围内的玩家。
        GameObject playerObject = new GameObject("MeleeEnemyLastKnownTargetTest");
        // 将玩家放在敌人右侧两单位。
        playerObject.transform.position = new Vector3(-101f, -100f, 0f);
        // 创建近战测试 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 设为普通近战类型。
        SetPrivateField(profile, "enemyType", EnemyType.Melee);
        // 设置四单位感应距离。
        SetPrivateField(profile, "sensingRange", 4f);
        // 设置低于玩家距离的冲刺距离以强制追击。
        SetPrivateField(profile, "dashDistance", 0.1f);
        // 设置每秒两单位的追击速度。
        SetPrivateField(profile, "moveSpeed", 2f);
        // 设置短重寻路间隔。
        SetPrivateField(profile, "pathRepathInterval", 0.01f);
        // 创建受测近战敌人。
        GameObject enemyObject = new GameObject("MeleeEnemyLastKnownControllerTest");
        // 将敌人放在测试区域左侧。
        enemyObject.transform.position = new Vector3(-103f, -100f, 0f);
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
        // 记录玩家仍在范围内时的最后位置。
        tick.Invoke(controller, new object[] { 0f });
        // 将玩家移出感应范围。
        playerObject.transform.position = new Vector3(-120f, -100f, 0f);
        // 推进半秒，以移动向已记录的位置。
        tick.Invoke(controller, new object[] { 0.5f });
        // 断言敌人仍向右侧的最后已知位置移动。
        Assert.That(enemyObject.transform.position.x, Is.GreaterThan(-103f));
        // 清理敌人对象。
        UnityEngine.Object.DestroyImmediate(enemyObject);
        // 清理 Profile。
        UnityEngine.Object.DestroyImmediate(profile);
        // 清理玩家。
        UnityEngine.Object.DestroyImmediate(playerObject);
        // 清理静态寻路器。
        UnityEngine.Object.DestroyImmediate(navigationObject);
    }

    // 验证近战抵达最后感应位置后开始短距离游走。
    [Test]
    public void MeleeEnemy_AfterReachingLastSensedPosition_StartsWandering()
    {
        // 保存本测试前的随机状态。
        UnityEngine.Random.State originalRandomState = UnityEngine.Random.state;
        // 固定游走方向以使测试可重复。
        UnityEngine.Random.InitState(12345);
        // 查找敌人控制器类型。
        Type controllerType = Type.GetType("EnemyController, LastPosition.Runtime");
        // 断言敌人控制器类型存在。
        Assert.That(controllerType, Is.Not.Null);
        // 创建测试静态寻路器对象。
        GameObject navigationObject = new GameObject("MeleeEnemyWanderNavigationTest");
        // 添加静态网格寻路组件。
        StaticGridPathfinder pathfinder = navigationObject.AddComponent<StaticGridPathfinder>();
        // 设置测试网格原点。
        SetPrivateField(pathfinder, "gridOrigin", new Vector2(-104.5f, -104.5f));
        // 设置覆盖测试坐标的十乘十网格。
        SetPrivateField(pathfinder, "gridSize", new Vector2Int(10, 10));
        // 设置一单位网格尺寸。
        SetPrivateField(pathfinder, "cellSize", 1f);
        // 重建无路障的测试网格。
        pathfinder.Rebuild();
        // 创建起初位于感应范围内的玩家。
        GameObject playerObject = new GameObject("MeleeEnemyWanderTargetTest");
        // 将玩家放在敌人右侧一单位。
        playerObject.transform.position = new Vector3(-102f, -100f, 0f);
        // 创建近战测试 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 设为普通近战类型。
        SetPrivateField(profile, "enemyType", EnemyType.Melee);
        // 设置四单位感应距离。
        SetPrivateField(profile, "sensingRange", 4f);
        // 设置低于玩家距离的冲刺距离以强制追击。
        SetPrivateField(profile, "dashDistance", 0.1f);
        // 设置每秒两单位的追击速度。
        SetPrivateField(profile, "moveSpeed", 2f);
        // 设置短重寻路间隔。
        SetPrivateField(profile, "pathRepathInterval", 0.01f);
        // 创建受测近战敌人。
        GameObject enemyObject = new GameObject("MeleeEnemyWanderControllerTest");
        // 将敌人放在玩家左侧。
        enemyObject.transform.position = new Vector3(-103f, -100f, 0f);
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
        // 记录最后一次感应位置。
        tick.Invoke(controller, new object[] { 0f });
        // 将玩家移出感应范围。
        playerObject.transform.position = new Vector3(-120f, -100f, 0f);
        // 推进到最后已知位置。
        tick.Invoke(controller, new object[] { 0.5f });
        // 推进一次以清除已到达的最后位置。
        tick.Invoke(controller, new object[] { 0f });
        // 记录游走开始前的位置。
        Vector3 positionBeforeWander = enemyObject.transform.position;
        // 推进半秒随机游走。
        tick.Invoke(controller, new object[] { 0.5f });
        // 断言敌人已经离开最后感应位置。
        Assert.That(Vector3.Distance(enemyObject.transform.position, positionBeforeWander), Is.GreaterThan(0.01f));
        // 恢复测试前的随机状态。
        UnityEngine.Random.state = originalRandomState;
        // 清理敌人对象。
        UnityEngine.Object.DestroyImmediate(enemyObject);
        // 清理 Profile。
        UnityEngine.Object.DestroyImmediate(profile);
        // 清理玩家。
        UnityEngine.Object.DestroyImmediate(playerObject);
        // 清理静态寻路器。
        UnityEngine.Object.DestroyImmediate(navigationObject);
    }

    // 验证近战冲刺命中路障时停止在路障前。
    [Test]
    public void MeleeEnemy_DashHitsObstacle_StopsBeforeObstacle()
    {
        // 查找敌人控制器类型。
        Type controllerType = Type.GetType("EnemyController, LastPosition.Runtime");
        // 断言敌人控制器类型存在。
        Assert.That(controllerType, Is.Not.Null);
        // 创建冲刺目标玩家。
        GameObject playerObject = new GameObject("MeleeEnemyDashObstacleTargetTest");
        // 将玩家放在敌人右侧两单位。
        playerObject.transform.position = new Vector3(-101f, -100f, 0f);
        // 创建阻挡冲刺的路障。
        GameObject obstacleObject = new GameObject("MeleeEnemyDashObstacleTest");
        // 设置路障层。
        obstacleObject.layer = LayerMask.NameToLayer("Obstacle");
        // 将路障放在冲刺直线路径中央。
        obstacleObject.transform.position = new Vector3(-102f, -100f, 0f);
        // 添加占据一单位的路障碰撞体。
        BoxCollider2D obstacleCollider = obstacleObject.AddComponent<BoxCollider2D>();
        // 设置路障碰撞体为一单位大小。
        obstacleCollider.size = Vector2.one;
        // 同步本帧写入的碰撞体位置。
        Physics2D.SyncTransforms();
        // 验证测试物理查询能命中该路障。
        RaycastHit2D obstacleHit = Physics2D.Raycast(new Vector2(-103f, -100f), Vector2.right, 2f, LayerMask.GetMask("Obstacle"));
        // 断言测试路障位于射线命中路径上。
        Assert.That(obstacleHit.collider, Is.EqualTo(obstacleCollider));
        // 创建近战测试 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 设为普通近战类型。
        SetPrivateField(profile, "enemyType", EnemyType.Melee);
        // 设置足够大的感应距离。
        SetPrivateField(profile, "sensingRange", 5f);
        // 设置零前摇以便立刻开始冲刺。
        SetPrivateField(profile, "attackWindupDuration", 0f);
        // 设置三单位冲刺距离。
        SetPrivateField(profile, "dashDistance", 3f);
        // 设置每秒四单位的冲刺速度。
        SetPrivateField(profile, "dashSpeed", 4f);
        // 创建受测近战敌人。
        GameObject enemyObject = new GameObject("MeleeEnemyDashObstacleControllerTest");
        // 将敌人放在路障左侧。
        enemyObject.transform.position = new Vector3(-103f, -100f, 0f);
        // 添加与近战 Prefab 一致的圆形碰撞体。
        enemyObject.AddComponent<CircleCollider2D>().radius = 0.25f;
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
        // 推进一次以进入冲刺状态。
        tick.Invoke(controller, new object[] { 0.01f });
        // 推进半秒以尝试穿过路障。
        tick.Invoke(controller, new object[] { 0.5f });
        // 断言敌人没有越过路障左边界。
        Assert.That(enemyObject.transform.position.x, Is.LessThan(-102.49f));
        // 清理敌人对象。
        UnityEngine.Object.DestroyImmediate(enemyObject);
        // 清理 Profile。
        UnityEngine.Object.DestroyImmediate(profile);
        // 清理玩家。
        UnityEngine.Object.DestroyImmediate(playerObject);
        // 清理路障。
        UnityEngine.Object.DestroyImmediate(obstacleObject);
    }

    // 验证近战接触玩家时通过 PlayerHealth 结算接触伤害。
    [Test]
    public void MeleeEnemy_HandlePlayerContact_UsesConfiguredContactDamage()
    {
        // 查找敌人控制器类型。
        Type controllerType = Type.GetType("EnemyController, LastPosition.Runtime");
        // 断言敌人控制器类型存在。
        Assert.That(controllerType, Is.Not.Null);
        // 创建承受接触伤害的玩家。
        GameObject playerObject = new GameObject("MeleeEnemyContactPlayerTest");
        // 添加玩家生命组件。
        PlayerHealth playerHealth = PlayerHealthTestFactory.AddConfigured(playerObject);
        // 添加玩家碰撞体。
        Collider2D playerCollider = playerObject.AddComponent<CircleCollider2D>();
        // 创建近战测试 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 设为普通近战类型。
        SetPrivateField(profile, "enemyType", EnemyType.Melee);
        // 设置十三点接触伤害。
        SetPrivateField(profile, "contactDamage", 13);
        // 创建受测近战敌人。
        GameObject enemyObject = new GameObject("MeleeEnemyContactControllerTest");
        // 添加敌人控制器。
        Component controller = enemyObject.AddComponent(controllerType);
        // 写入近战 Profile。
        SetPrivateField(controller, "profile", profile);
        // 查找接触伤害处理入口。
        MethodInfo handlePlayerContact = controllerType.GetMethod("HandlePlayerContact", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言接触伤害处理入口存在。
        Assert.That(handlePlayerContact, Is.Not.Null);
        // 传入玩家碰撞体模拟一次接触。
        handlePlayerContact.Invoke(controller, new object[] { playerCollider });
        // 断言玩家只损失配置的接触伤害。
        Assert.That(playerHealth.CurrentHealth, Is.EqualTo(playerHealth.MaxHealth - 13));
        // 清理敌人对象。
        UnityEngine.Object.DestroyImmediate(enemyObject);
        // 清理 Profile。
        UnityEngine.Object.DestroyImmediate(profile);
        // 清理玩家。
        UnityEngine.Object.DestroyImmediate(playerObject);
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

    // 清理测试创建的非模板敌人弹体。
    private static void DestroyProjectileInstances(Type projectileType, Component projectilePrefab)
    {
        // 遍历当前所有敌人弹体。
        foreach (UnityEngine.Object item in UnityEngine.Object.FindObjectsOfType(projectileType))
        {
            // 将对象转换为组件。
            Component projectile = item as Component;
            // 跳过模板本身与空对象。
            if (projectile == null || projectile == projectilePrefab)
            {
                // 继续检查下一枚弹体。
                continue;
            }

            // 立即清理运行时生成的弹体。
            UnityEngine.Object.DestroyImmediate(projectile.gameObject);
        }
    }

    // 删除本测试类创建的场景临时对象。
    private static void DestroyTestObjects()
    {
        // 遍历当前已加载场景中的全部对象。
        foreach (GameObject item in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            // 跳过非测试命名的场景对象。
            if (!item.name.EndsWith("Test", StringComparison.Ordinal) && !item.name.EndsWith("Template", StringComparison.Ordinal))
            {
                // 继续检查下一个对象。
                continue;
            }

            // 立即清理测试创建的场景对象。
            UnityEngine.Object.DestroyImmediate(item);
        }
    }
}
