/*
 * 验证敌人生命、玩家弹体伤害与单次死亡结算。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

// 定义敌人生命组件的 PlayMode 测试。
public class EnemyHealthTests
{
    [Test]
    public void EnemyHealth_UsesOnlyFormalRuntimeConfiguration()
    {
        FieldInfo legacyController = typeof(EnemyHealth).GetField("enemyController", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(legacyController, Is.Null);
    }

    [Test]
    public void EnemyLifecycleEffect_DoesNotToggleLegacyController()
    {
        GameObject enemyObject = new GameObject("LegacyLifecycleEnemyHealthTest");
        EnemyController controller = enemyObject.AddComponent<EnemyController>();
        EnemyLifecycleEffect effect = enemyObject.AddComponent<EnemyLifecycleEffect>();
        MethodInfo setEnemyActive = typeof(EnemyLifecycleEffect).GetMethod("SetEnemyActive", BindingFlags.Instance | BindingFlags.NonPublic);

        Assert.That(setEnemyActive, Is.Not.Null);
        setEnemyActive.Invoke(effect, new object[] { false });

        Assert.That(controller.enabled, Is.True);
    }

    [Test]
    public void EnemyHealth_UsesRuntimeProfile()
    {
        EnemyProfile runtimeProfile = ScriptableObject.CreateInstance<EnemyProfile>();
        SetPrivateField(runtimeProfile, "maxHealth", 17);

        GameObject enemyObject = new GameObject("RuntimePriorityEnemyHealthTest");
        EnemyRuntime runtime = enemyObject.AddComponent<EnemyRuntime>();
        SetPrivateField(runtime, "profile", runtimeProfile);
        EnemyHealth health = enemyObject.AddComponent<EnemyHealth>();

        Assert.That(health.MaxHealth, Is.EqualTo(17));

        UnityEngine.Object.DestroyImmediate(runtimeProfile);
    }

    [Test]
    public void EnemyHealth_DeathStopsFormalBehaviourComponents()
    {
        GameObject enemyObject = new GameObject("FormalDeathEnemyHealthTest");
        enemyObject.AddComponent<Rigidbody2D>();
        enemyObject.AddComponent<EnemyRuntime>();
        EnemyBodyMotor motor = enemyObject.AddComponent<EnemyBodyMotor>();
        EnemyRangedWeapon weapon = enemyObject.AddComponent<EnemyRangedWeapon>();
        RangedEnemyBrain rangedBrain = enemyObject.AddComponent<RangedEnemyBrain>();
        PursuitEnemyBrain pursuitBrain = enemyObject.AddComponent<PursuitEnemyBrain>();
        EnemyLifecycleEffect effect = enemyObject.AddComponent<EnemyLifecycleEffect>();
        SetPrivateField(effect, "deathEffectDuration", 1f);
        EnemyContactHitbox hitbox = new GameObject("FormalHitboxEnemyHealthTest").AddComponent<EnemyContactHitbox>();
        hitbox.transform.SetParent(enemyObject.transform);
        EnemyHealth health = enemyObject.AddComponent<EnemyHealth>();

        health.TryTakeDamage(health.MaxHealth);

        Assert.That(motor.enabled, Is.False);
        Assert.That(weapon.enabled, Is.False);
        Assert.That(rangedBrain.enabled, Is.False);
        Assert.That(pursuitBrain.enabled, Is.False);
        Assert.That(hitbox.enabled, Is.False);
    }

    // 每次测试后清理临时对象。
    [TearDown]
    public void TearDown()
    {
        // 清理名称明确的测试对象。
        foreach (GameObject item in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            // 只删除本测试创建的对象。
            if (item != null && item.name.EndsWith("EnemyHealthTest", StringComparison.Ordinal))
            {
                // 立即清理测试对象。
                UnityEngine.Object.DestroyImmediate(item);
            }
        }
    }

    // 验证生命从 EnemyProfile 读取且死亡只结算一次。
    [Test]
    public void EnemyHealth_UsesProfileHealthAndDiesOnlyOnce()
    {
        // 查找尚未实现的敌人生命类型。
        Type healthType = Type.GetType("EnemyHealth, LastPosition.Runtime");
        // 断言敌人生命类型存在。
        Assert.That(healthType, Is.Not.Null);
        // 创建用于测试的敌人 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 将测试生命设为十二点。
        SetPrivateField(profile, "maxHealth", 12);
        // 创建敌人对象并挂载正式运行时配置。
        GameObject enemyObject = new GameObject("ProfileEnemyHealthTest");
        EnemyRuntime runtime = enemyObject.AddComponent<EnemyRuntime>();
        SetPrivateField(runtime, "profile", profile);
        // 添加待测生命组件。
        Component health = enemyObject.AddComponent(healthType);
        // 读取敌人当前生命。
        int currentHealth = (int)healthType.GetProperty("CurrentHealth").GetValue(health);
        // 断言初始生命等于 Profile。
        Assert.That(currentHealth, Is.EqualTo(12));
        // 获取伤害结算方法。
        MethodInfo tryTakeDamage = healthType.GetMethod("TryTakeDamage");
        // 首次致命伤害应生效。
        bool firstDamage = (bool)tryTakeDamage.Invoke(health, new object[] { 12 });
        // 重复伤害不得再次结算。
        bool secondDamage = (bool)tryTakeDamage.Invoke(health, new object[] { 1 });
        // 断言首次伤害造成死亡。
        Assert.That(firstDamage, Is.True);
        // 断言重复伤害被拒绝。
        Assert.That(secondDamage, Is.False);
        // 断言敌人已死亡。
        Assert.That((bool)healthType.GetProperty("IsDead").GetValue(health), Is.True);
        // 清理测试 Profile。
        UnityEngine.Object.DestroyImmediate(profile);
    }

    // 验证玩家弹体命中敌人时只扣除一次攻击伤害。
    [Test]
    public void PlayerProjectile_HandleImpact_DamagesEnemyOnlyOnce()
    {
        // 查找尚未实现的敌人生命类型。
        Type healthType = Type.GetType("EnemyHealth, LastPosition.Runtime");
        // 断言敌人生命类型存在。
        Assert.That(healthType, Is.Not.Null);
        // 创建生命为十点的敌人 Profile。
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        // 配置测试敌人的最大生命。
        SetPrivateField(profile, "maxHealth", 10);
        // 创建敌人对象。
        GameObject enemyObject = new GameObject("ProjectileTargetEnemyHealthTest");
        // 设置敌人层以符合投射物命中规则。
        enemyObject.layer = LayerMask.NameToLayer("Enemy");
        EnemyRuntime runtime = enemyObject.AddComponent<EnemyRuntime>();
        SetPrivateField(runtime, "profile", profile);
        // 添加待测生命组件。
        Component health = enemyObject.AddComponent(healthType);
        // 添加供投射物识别的碰撞体。
        Collider2D enemyCollider = enemyObject.AddComponent<CircleCollider2D>();
        // 创建玩家投射物对象。
        GameObject projectileObject = new GameObject("DamageProjectileEnemyHealthTest");
        // 添加投射物组件。
        PlayerProjectile projectile = projectileObject.AddComponent<PlayerProjectile>();
        // 写入六点测试伤害。
        SetPrivateField(projectile, "damage", 6);
        // 查找投射物内部的命中处理入口。
        MethodInfo handleImpact = typeof(PlayerProjectile).GetMethod("HandleImpact", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言命中处理入口存在。
        Assert.That(handleImpact, Is.Not.Null);
        // 首次命中敌人。
        bool firstImpact = (bool)handleImpact.Invoke(projectile, new object[] { enemyCollider });
        // 重复命中同一敌人。
        bool secondImpact = (bool)handleImpact.Invoke(projectile, new object[] { enemyCollider });
        // 断言首次命中有效。
        Assert.That(firstImpact, Is.True);
        // 断言重复命中被拒绝。
        Assert.That(secondImpact, Is.False);
        // 断言敌人只损失一次六点伤害。
        Assert.That((int)healthType.GetProperty("CurrentHealth").GetValue(health), Is.EqualTo(4));
        // 清理测试 Profile。
        UnityEngine.Object.DestroyImmediate(profile);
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
