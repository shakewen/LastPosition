/*
 * 验证随机波次在清场前不会刷出下一波敌人。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// 定义测试房波次控制器的 PlayMode 测试。
public class TestRoomWaveControllerTests
{
    // 每次测试后清理临时对象。
    [TearDown]
    public void TearDown()
    {
        // 清理名称明确的测试对象。
        foreach (GameObject item in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            // 只删除本测试创建的对象。
            if (item.name.Contains("WaveTest"))
            {
                // 立即清理测试对象。
                UnityEngine.Object.DestroyImmediate(item);
            }
        }
    }

    // 验证每波只随机一次，且随机数始终位于配置范围内。
    [Test]
    public void WaveController_RollsOneFixedEnemyCountInsideConfiguredRange()
    {
        // 创建波次控制器类型。
        Type controllerType = Type.GetType("TestRoomWaveController, LastPosition.Runtime");
        // 断言波次控制器类型存在。
        Assert.That(controllerType, Is.Not.Null);
        // 创建配置完成的波次控制器。
        Component controller = CreateConfiguredController(controllerType, 2, 3, 1);
        // 开始第一波。
        controllerType.GetMethod("BeginRun").Invoke(controller, null);
        // 推进一次以刷出第一只敌人。
        controllerType.GetMethod("Tick").Invoke(controller, new object[] { 0f });
        // 读取本轮随机结果。
        int plannedCount = (int)controllerType.GetProperty("PlannedEnemyCount").GetValue(controller);
        // 在本轮仍有敌人存活时推进很长时间。
        controllerType.GetMethod("Tick").Invoke(controller, new object[] { 5f });
        // 断言随机结果位于最小与最大值之间。
        Assert.That(plannedCount, Is.InRange(2, 3));
        // 断言当前波次期间随机结果保持不变。
        Assert.That((int)controllerType.GetProperty("PlannedEnemyCount").GetValue(controller), Is.EqualTo(plannedCount));
    }

    // 验证必须等当前全部敌人死亡后才开始下一波。
    [Test]
    public void WaveController_WaitsForAllEnemiesToDieBeforeStartingNextWave()
    {
        // 创建波次控制器类型。
        Type controllerType = Type.GetType("TestRoomWaveController, LastPosition.Runtime");
        // 查找敌人生命类型。
        Type healthType = Type.GetType("EnemyHealth, LastPosition.Runtime");
        // 断言所需类型存在。
        Assert.That(controllerType, Is.Not.Null);
        Assert.That(healthType, Is.Not.Null);
        // 创建每波固定两只敌人的控制器。
        Component controller = CreateConfiguredController(controllerType, 2, 2, 2);
        // 开始第一波。
        controllerType.GetMethod("BeginRun").Invoke(controller, null);
        // 刷出第一只敌人。
        controllerType.GetMethod("Tick").Invoke(controller, new object[] { 0f });
        // 刷出第二只敌人。
        controllerType.GetMethod("Tick").Invoke(controller, new object[] { 0.05f });
        // 推进至等待清场状态。
        controllerType.GetMethod("Tick").Invoke(controller, new object[] { 0f });
        // 取得当前第一波生成的两只敌人。
        UnityEngine.Object[] allHealths = UnityEngine.Object.FindObjectsByType(healthType, FindObjectsSortMode.None);
        // 创建只包含运行时生成实例的列表。
        System.Collections.Generic.List<UnityEngine.Object> healths = new System.Collections.Generic.List<UnityEngine.Object>();
        // 过滤掉作为模板直接摆放在测试场景中的对象。
        foreach (UnityEngine.Object item in allHealths)
        {
            // 只保留 Instantiate 创建的克隆实例。
            if (item.name.Contains("(Clone)"))
            {
                // 记录当前运行时敌人。
                healths.Add(item);
            }
        }
        // 断言当前波次生成两只敌人。
        Assert.That(healths.Count, Is.EqualTo(2));
        // 杀死其中一只敌人。
        healthType.GetMethod("TryTakeDamage").Invoke(healths[0], new object[] { 999 });
        // 即使等待很久也不能在尚未清场时进入下一波。
        controllerType.GetMethod("Tick").Invoke(controller, new object[] { 10f });
        // 断言仍处于第一波。
        Assert.That((int)controllerType.GetProperty("CurrentWave").GetValue(controller), Is.EqualTo(1));
        // 杀死本波最后一只敌人。
        healthType.GetMethod("TryTakeDamage").Invoke(healths[1], new object[] { 999 });
        // 先进入下一波等待时间。
        controllerType.GetMethod("Tick").Invoke(controller, new object[] { 0f });
        // 延迟未结束时仍保持第一波。
        controllerType.GetMethod("Tick").Invoke(controller, new object[] { 1.99f });
        // 断言下一波尚未开始。
        Assert.That((int)controllerType.GetProperty("CurrentWave").GetValue(controller), Is.EqualTo(1));
        // 补足最后的延迟时间。
        controllerType.GetMethod("Tick").Invoke(controller, new object[] { 0.01f });
        // 断言第二波现在才开始。
        Assert.That((int)controllerType.GetProperty("CurrentWave").GetValue(controller), Is.EqualTo(2));
    }

    // 创建绑定现有敌人模板与出生点的测试波次控制器。
    private static Component CreateConfiguredController(Type controllerType, int minimumEnemies, int maximumEnemies, int waveCount)
    {
        // 创建默认敌人 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 创建包含控制器和生命组件的敌人模板。
        GameObject enemyTemplate = new GameObject("EnemyTemplateWaveTest");
        // 添加敌人控制器。
        EnemyController enemyController = enemyTemplate.AddComponent<EnemyController>();
        // 写入敌人 Profile。
        SetPrivateField(enemyController, "profile", profile);
        // 添加待测敌人生命组件。
        enemyTemplate.AddComponent(Type.GetType("EnemyHealth, LastPosition.Runtime"));
        // 创建场景出生点。
        GameObject spawnPoint = new GameObject("SpawnPointWaveTest");
        // 创建波次控制器对象。
        GameObject controllerObject = new GameObject("WaveControllerWaveTest");
        // 添加待测波次控制器。
        Component controller = controllerObject.AddComponent(controllerType);
        // 注入两类敌人模板。
        SetPrivateField(controller, "rangedPrefab", enemyTemplate);
        SetPrivateField(controller, "meleePrefab", enemyTemplate);
        // 注入一个场景出生点。
        SetPrivateField(controller, "spawnPoints", new[] { spawnPoint.transform });
        // 配置测试需要的轮数与每轮人数。
        SetPrivateField(controller, "waveCount", waveCount);
        SetPrivateField(controller, "minEnemiesPerWave", minimumEnemies);
        SetPrivateField(controller, "maxEnemiesPerWave", maximumEnemies);
        // 配置短刷怪间隔。
        SetPrivateField(controller, "spawnInterval", 0.05f);
        // 配置两秒下一波延迟。
        SetPrivateField(controller, "nextWaveDelay", 2f);
        // 返回配置完成的控制器。
        return controller;
    }

    // 通过反射写入测试对象私有字段。
    private static void SetPrivateField(object target, string fieldName, object value)
    {
        // 查找目标私有字段。
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言字段存在。
        Assert.That(field, Is.Not.Null);
        // 写入测试值。
        field.SetValue(target, value);
    }
}
