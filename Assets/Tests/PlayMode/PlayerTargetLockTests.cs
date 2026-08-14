/*
 * 验证玩家攻击锁定始终选择范围内最近的敌人。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// 定义玩家攻击锁定的 PlayMode 测试。
public sealed class PlayerTargetLockTests
{
    // 验证锁定器选择范围内最近敌人。
    [Test]
    public void RefreshTarget_WithTwoEnemies_SelectsNearestEnemy()
    {
        // 查找待实现的锁定器类型。
        Type lockType = Type.GetType("PlayerTargetLock, LastPosition.Runtime");
        // 断言锁定器类型存在。
        Assert.That(lockType, Is.Not.Null);
        // 创建玩家对象。
        GameObject playerObject = new GameObject("TargetLockPlayerTest");
        // 添加受测锁定器。
        Component targetLock = playerObject.AddComponent(lockType);
        // 创建较远敌人。
        GameObject farEnemy = CreateEnemy("TargetLockFarEnemyTest", new Vector2(4f, 0f));
        // 创建较近敌人。
        GameObject nearEnemy = CreateEnemy("TargetLockNearEnemyTest", new Vector2(2f, 0f));
        // 查找刷新锁定入口。
        MethodInfo refreshTarget = lockType.GetMethod("RefreshTarget");
        // 断言刷新入口存在。
        Assert.That(refreshTarget, Is.Not.Null);
        // 刷新当前锁定目标。
        refreshTarget.Invoke(targetLock, null);
        // 查找当前锁定目标属性。
        PropertyInfo currentTarget = lockType.GetProperty("CurrentTarget");
        // 断言当前锁定目标属性存在。
        Assert.That(currentTarget, Is.Not.Null);
        // 断言最近敌人成为锁定目标。
        Assert.That(currentTarget.GetValue(targetLock), Is.EqualTo(nearEnemy.transform));
        // 清理较远敌人。
        UnityEngine.Object.DestroyImmediate(farEnemy);
        // 清理较近敌人。
        UnityEngine.Object.DestroyImmediate(nearEnemy);
        // 清理玩家。
        UnityEngine.Object.DestroyImmediate(playerObject);
    }

    [Test]
    public void RefreshTarget_WithFormalEnemyBodyLayer_SelectsEnemy()
    {
        Type lockType = Type.GetType("PlayerTargetLock, LastPosition.Runtime");
        Assert.That(lockType, Is.Not.Null);

        GameObject playerObject = new GameObject("TargetLockFormalEnemyPlayerTest");
        Component targetLock = playerObject.AddComponent(lockType);
        GameObject formalEnemy = CreateEnemy("TargetLockFormalEnemyTest", new Vector2(2f, 0f), "EnemyBody");

        lockType.GetMethod("RefreshTarget").Invoke(targetLock, null);

        Assert.That(lockType.GetProperty("CurrentTarget").GetValue(targetLock), Is.EqualTo(formalEnemy.transform));

        UnityEngine.Object.DestroyImmediate(formalEnemy);
        UnityEngine.Object.DestroyImmediate(playerObject);
    }

    // 创建带 Enemy 层碰撞体的测试敌人。
    private static GameObject CreateEnemy(string name, Vector2 position)
    {
        return CreateEnemy(name, position, "Enemy");
    }

    private static GameObject CreateEnemy(string name, Vector2 position, string layerName)
    {
        // 创建敌人对象。
        GameObject enemyObject = new GameObject(name);
        // 设置敌人层。
        enemyObject.layer = LayerMask.NameToLayer(layerName);
        // 设置敌人位置。
        enemyObject.transform.position = position;
        // 添加供锁定范围查询的碰撞体。
        enemyObject.AddComponent<CircleCollider2D>().radius = 0.25f;
        // 返回测试敌人。
        return enemyObject;
    }
}
