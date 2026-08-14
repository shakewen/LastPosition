// 引入反射工具，用于在运行时代码创建前验证期望接口。
using System.Reflection;
// 引入 NUnit 断言工具。
using NUnit.Framework;
// 引入 Unity 基础组件类型。
using UnityEngine;

// 定义玩家生命组件的 PlayMode 测试。
public class PlayerHealthTests
{
    [UnityEngine.TestTools.UnityTest]
    public System.Collections.IEnumerator TryTakeDamage_FlashesSpriteUntilHitInvulnerabilityEnds()
    {
        GameObject player = new GameObject("PlayerHitFlashTest");
        try
        {
            SpriteRenderer renderer = player.AddComponent<SpriteRenderer>();
            PlayerHealth health = PlayerHealthTestFactory.AddConfigured(player);

            Assert.That(health.TryTakeDamage(10), Is.True);
            yield return null;

            PropertyInfo isHitFlashing = health.GetType().GetProperty("IsHitFlashing");
            Assert.That(isHitFlashing, Is.Not.Null);
            Assert.That((bool)isHitFlashing.GetValue(health), Is.True);
            Assert.That(renderer.color.a, Is.LessThan(1f));

            yield return new WaitForSeconds(1.1f);

            Assert.That((bool)isHitFlashing.GetValue(health), Is.False);
            Assert.That(renderer.color.a, Is.EqualTo(1f));
        }
        finally
        {
            Object.DestroyImmediate(player);
        }
    }

    // 验证真实伤害只在首次生效，并且不会刷新受击无敌时间。
    [Test]
    public void TryTakeDamage_AppliesDamageOnceAndDoesNotRefreshHitInvulnerability()
    {
        // 创建隔离的玩家物体。
        GameObject player = new GameObject("PlayerHealthTest");
        // 通过名称添加尚未实现的组件，使缺失功能表现为测试失败而非编译错误。
        PlayerHealth health = PlayerHealthTestFactory.AddConfigured(player);
        // 断言生命组件存在。
        Assert.That(health, Is.Not.Null);
        // 查找真实伤害入口。
        MethodInfo tryTakeDamage = health.GetType().GetMethod("TryTakeDamage");
        // 断言真实伤害入口存在。
        Assert.That(tryTakeDamage, Is.Not.Null);
        // 查找当前生命属性。
        PropertyInfo currentHealth = health.GetType().GetProperty("CurrentHealth");
        // 断言当前生命属性存在。
        Assert.That(currentHealth, Is.Not.Null);
        // 查找受击无敌结束时间属性。
        PropertyInfo hitInvulnerabilityEndTime = health.GetType().GetProperty("HitInvulnerabilityEndTime");
        // 断言受击无敌结束时间属性存在。
        Assert.That(hitInvulnerabilityEndTime, Is.Not.Null);
        // 施加首次真实伤害。
        bool firstDamageApplied = (bool)tryTakeDamage.Invoke(health, new object[] { 10 });
        // 记录首次受击后的无敌结束时间。
        float firstEndTime = (float)hitInvulnerabilityEndTime.GetValue(health);
        // 施加无敌期间的第二次伤害。
        bool secondDamageApplied = (bool)tryTakeDamage.Invoke(health, new object[] { 10 });
        // 断言首次伤害生效。
        Assert.That(firstDamageApplied, Is.True);
        // 断言首次伤害减少生命。
        Assert.That((int)currentHealth.GetValue(health), Is.EqualTo(90));
        // 断言无敌期间的伤害被忽略。
        Assert.That(secondDamageApplied, Is.False);
        // 断言无敌结束时间不会被第二次伤害刷新。
        Assert.That((float)hitInvulnerabilityEndTime.GetValue(health), Is.EqualTo(firstEndTime));
        // 清理测试物体。
        Object.DestroyImmediate(player);
    }

    // 验证闪避无敌不会扣血或开启受击无敌。
    [Test]
    public void GrantDodgeInvulnerability_RejectsDamageWithoutStartingHitInvulnerability()
    {
        // 创建隔离的玩家物体。
        GameObject player = new GameObject("PlayerDodgeInvulnerabilityTest");
        // 通过名称添加尚未实现的组件，使缺失功能表现为测试失败而非编译错误。
        PlayerHealth health = PlayerHealthTestFactory.AddConfigured(player);
        // 断言生命组件存在。
        Assert.That(health, Is.Not.Null);
        // 查找闪避无敌入口。
        MethodInfo grantDodgeInvulnerability = health.GetType().GetMethod("GrantDodgeInvulnerability");
        // 断言闪避无敌入口存在。
        Assert.That(grantDodgeInvulnerability, Is.Not.Null);
        // 查找真实伤害入口。
        MethodInfo tryTakeDamage = health.GetType().GetMethod("TryTakeDamage");
        // 断言真实伤害入口存在。
        Assert.That(tryTakeDamage, Is.Not.Null);
        // 查找当前生命属性。
        PropertyInfo currentHealth = health.GetType().GetProperty("CurrentHealth");
        // 断言当前生命属性存在。
        Assert.That(currentHealth, Is.Not.Null);
        // 查找受击无敌状态属性。
        PropertyInfo isHitInvulnerable = health.GetType().GetProperty("IsHitInvulnerable");
        // 断言受击无敌状态属性存在。
        Assert.That(isHitInvulnerable, Is.Not.Null);
        // 授予短暂闪避无敌。
        grantDodgeInvulnerability.Invoke(health, null);
        // 尝试施加伤害。
        bool damageApplied = (bool)tryTakeDamage.Invoke(health, new object[] { 10 });
        // 断言闪避无敌会阻止伤害。
        Assert.That(damageApplied, Is.False);
        // 断言闪避无敌不会改变生命。
        Assert.That((int)currentHealth.GetValue(health), Is.EqualTo(100));
        // 断言闪避无敌不会开启受击无敌。
        Assert.That((bool)isHitInvulnerable.GetValue(health), Is.False);
        // 清理测试物体。
        Object.DestroyImmediate(player);
    }
}
