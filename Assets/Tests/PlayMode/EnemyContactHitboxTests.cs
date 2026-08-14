/*
 * 验证敌人子 Trigger 通过运行时配置对玩家施加一次接触伤害。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class EnemyContactHitboxTests
{
    [UnityEngine.TestTools.UnityTest]
    public System.Collections.IEnumerator OnTriggerStay2D_AppliesDamageAgainAfterHitInvulnerabilityEnds()
    {
        Type hitboxType = Type.GetType("EnemyContactHitbox, LastPosition.Runtime");
        Assert.That(hitboxType, Is.Not.Null);

        GameObject playerObject = new GameObject("Player");
        GameObject hurtboxObject = new GameObject("PlayerHurtbox");
        GameObject enemyObject = new GameObject("Enemy");
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        try
        {
            PlayerHealth player = PlayerHealthTestFactory.AddConfigured(playerObject);
            hurtboxObject.transform.SetParent(playerObject.transform);
            Collider2D hurtbox = hurtboxObject.AddComponent<CircleCollider2D>();
            SetField(profile, "contactDamage", 7);

            EnemyRuntime runtime = enemyObject.AddComponent<EnemyRuntime>();
            SetField(runtime, "profile", profile);
            Component hitbox = enemyObject.AddComponent(hitboxType);
            SetField(hitbox, "runtime", runtime);
            MethodInfo onTriggerStay = hitboxType.GetMethod("OnTriggerStay2D", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(onTriggerStay, Is.Not.Null);

            onTriggerStay.Invoke(hitbox, new object[] { hurtbox });
            onTriggerStay.Invoke(hitbox, new object[] { hurtbox });
            Assert.That(player.CurrentHealth, Is.EqualTo(player.MaxHealth - 7));

            yield return new WaitForSeconds(1.1f);

            onTriggerStay.Invoke(hitbox, new object[] { hurtbox });
            Assert.That(player.CurrentHealth, Is.EqualTo(player.MaxHealth - 14));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(profile);
            UnityEngine.Object.DestroyImmediate(enemyObject);
            UnityEngine.Object.DestroyImmediate(playerObject);
        }
    }

    [Test]
    public void ProcessTrigger_WhenColliderBelongsToPlayer_AppliesConfiguredContactDamageOnce()
    {
        Type hitboxType = Type.GetType("EnemyContactHitbox, LastPosition.Runtime");
        Assert.That(hitboxType, Is.Not.Null);

        GameObject playerObject = new GameObject("Player");
        GameObject hurtboxObject = new GameObject("PlayerHurtbox");
        GameObject enemyObject = new GameObject("Enemy");
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        try
        {
            PlayerHealth player = PlayerHealthTestFactory.AddConfigured(playerObject);
            hurtboxObject.transform.SetParent(playerObject.transform);
            Collider2D hurtbox = hurtboxObject.AddComponent<CircleCollider2D>();
            SetField(profile, "contactDamage", 7);

            EnemyRuntime runtime = enemyObject.AddComponent<EnemyRuntime>();
            SetField(runtime, "profile", profile);
            Component hitbox = enemyObject.AddComponent(hitboxType);
            SetField(hitbox, "runtime", runtime);
            MethodInfo processTrigger = hitboxType.GetMethod("ProcessTrigger");
            Assert.That(processTrigger, Is.Not.Null);

            bool applied = (bool)processTrigger.Invoke(hitbox, new object[] { hurtbox });

            Assert.That(applied, Is.True);
            Assert.That(player.CurrentHealth, Is.EqualTo(player.MaxHealth - 7));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(profile);
            UnityEngine.Object.DestroyImmediate(enemyObject);
            UnityEngine.Object.DestroyImmediate(playerObject);
        }
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Missing field: {fieldName}");
        field.SetValue(target, value);
    }
}
