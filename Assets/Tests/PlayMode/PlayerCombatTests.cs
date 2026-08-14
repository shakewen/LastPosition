// 引入反射工具，用于先验证尚未实现的战斗组件接口。
using System;
using System.Collections.Generic;
using System.Reflection;
// 引入 NUnit 断言工具。
using NUnit.Framework;
// 引入 Unity 基础组件类型。
using UnityEngine;

// 定义玩家卡牌战斗的 PlayMode 测试。
public class PlayerCombatTests
{
    [Test]
    public void PlayerCombat_UsesApplicationFeatureAndRuntimeActionPort()
    {
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        Type actionPortType = Type.GetType("LastPosition.Application.Combat.IPlayerCardActionPort, LastPosition.Application");

        Assert.That(playerCombatType, Is.Not.Null);
        Assert.That(actionPortType, Is.Not.Null);
        Assert.That(actionPortType.IsAssignableFrom(playerCombatType), Is.True);
        Assert.That(playerCombatType.GetField("combatFeature", BindingFlags.Instance | BindingFlags.NonPublic), Is.Not.Null);
        Assert.That(playerCombatType.GetField("cardExecutor", BindingFlags.Instance | BindingFlags.NonPublic), Is.Null);
    }

    // 验证手牌节奏和三张卡牌资产可在 PlayerCombat Inspector 调整。
    [Test]
    public void SerializedFields_ExposeHandTuningAndCardDefinitions()
    {
        // 查找运行时战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 断言战斗组件类型存在。
        Assert.That(playerCombatType, Is.Not.Null);
        // 断言初始手牌、上限和补牌间隔字段均已序列化。
        AssertSerializedField(playerCombatType, "initialHandSize");
        AssertSerializedField(playerCombatType, "handLimit");
        AssertSerializedField(playerCombatType, "drawInterval");
        // 断言三张基础牌资产引用均已序列化。
        AssertSerializedField(playerCombatType, "attackCardDefinition");
        AssertSerializedField(playerCombatType, "dodgeCardDefinition");
        AssertSerializedField(playerCombatType, "healCardDefinition");
    }

    // 验证失败的用牌尝试只通知显示层一次，成功尝试不会通知。
    [Test]
    public void HandleInputAttemptResult_NotifiesOnlyRejectedUses()
    {
        // 查找运行时战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 断言战斗组件类型存在。
        Assert.That(playerCombatType, Is.Not.Null);
        // 查找失败用牌通知事件。
        EventInfo useRejectedEvent = playerCombatType.GetEvent("UseRejected");
        // 查找处理用牌结果的方法。
        MethodInfo handleInputAttemptResult = playerCombatType.GetMethod("HandleInputAttemptResult");
        // 断言通知事件存在。
        Assert.That(useRejectedEvent, Is.Not.Null);
        // 断言处理入口存在。
        Assert.That(handleInputAttemptResult, Is.Not.Null);
        // 创建隔离的玩家测试物体。
        GameObject player = new GameObject("RejectedUseNotificationTest");
        // 添加生命组件以满足战斗组件依赖。
        PlayerHealthTestFactory.AddConfigured(player);
        // 添加受测战斗组件。
        Component combat = player.AddComponent(playerCombatType);
        // 记录收到失败通知的次数。
        int rejectedCount = 0;
        // 创建用于统计通知次数的委托。
        Action onUseRejected = () => rejectedCount++;
        // 订阅失败用牌通知。
        useRejectedEvent.AddEventHandler(combat, onUseRejected);
        // 报告一次失败的用牌尝试。
        handleInputAttemptResult.Invoke(combat, new object[] { false });
        // 断言失败尝试只通知一次。
        Assert.That(rejectedCount, Is.EqualTo(1));
        // 报告一次成功的用牌尝试。
        handleInputAttemptResult.Invoke(combat, new object[] { true });
        // 断言成功尝试不会增加失败通知。
        Assert.That(rejectedCount, Is.EqualTo(1));
        // 取消订阅测试委托。
        useRejectedEvent.RemoveEventHandler(combat, onUseRejected);
        // 清理临时玩家测试物体。
        UnityEngine.Object.DestroyImmediate(player);
    }

    // 验证满血使用恢复牌时消耗该牌并授予一次性护盾。
    [Test]
    public void TryUseHeal_WhenHealthIsFull_ConsumesHealCardAndGrantsShield()
    {
        // 创建隔离的玩家物体。
        GameObject player = new GameObject("FullHealthCombatTest");
        // 添加生命组件。
        PlayerHealthTestFactory.AddConfigured(player);
        // 查找运行时程序集中的战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 断言战斗组件类型存在。
        Assert.That(playerCombatType, Is.Not.Null);
        // 添加受测战斗组件。
        Component combat = player.AddComponent(playerCombatType);
        // 取得并配置手牌。
        HandController hand = GetHand(combat);
        // 只保留一张恢复牌。
        SetCards(hand, CardType.Heal);
        // 查找恢复牌使用入口。
        MethodInfo tryUseHeal = playerCombatType.GetMethod("TryUseHeal");
        // 断言恢复牌使用入口存在。
        Assert.That(tryUseHeal, Is.Not.Null);
        // 尝试在满血时使用恢复牌。
        bool consumed = (bool)tryUseHeal.Invoke(combat, null);
        // 断言恢复牌被消耗。
        Assert.That(consumed, Is.True);
        // 断言恢复牌离开手牌。
        Assert.That(hand.Count, Is.EqualTo(0));
        // 断言玩家获得一次性护盾。
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        Assert.That(health.HasOneHitShield, Is.True);
        // 清理测试物体。
        UnityEngine.Object.DestroyImmediate(player);
    }

    // 验证受伤后使用恢复牌会恢复生命并消耗该牌。
    [Test]
    public void TryUseHeal_WhenHealthIsMissing_RestoresHealthAndConsumesHealCard()
    {
        // 创建隔离的玩家物体。
        GameObject player = new GameObject("MissingHealthCombatTest");
        // 添加生命组件并保存引用。
        PlayerHealth health = PlayerHealthTestFactory.AddConfigured(player);
        // 施加首次真实伤害。
        health.TryTakeDamage(40);
        // 查找运行时程序集中的战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 断言战斗组件类型存在。
        Assert.That(playerCombatType, Is.Not.Null);
        // 添加受测战斗组件。
        Component combat = player.AddComponent(playerCombatType);
        // 取得并配置手牌。
        HandController hand = GetHand(combat);
        // 只保留一张恢复牌。
        SetCards(hand, CardType.Heal);
        // 查找恢复牌使用入口。
        MethodInfo tryUseHeal = playerCombatType.GetMethod("TryUseHeal");
        // 断言恢复牌使用入口存在。
        Assert.That(tryUseHeal, Is.Not.Null);
        // 尝试使用恢复牌。
        bool consumed = (bool)tryUseHeal.Invoke(combat, null);
        // 断言恢复牌被消耗。
        Assert.That(consumed, Is.True);
        // 断言恢复牌按默认数值恢复生命。
        Assert.That(health.CurrentHealth, Is.EqualTo(85));
        // 断言恢复牌离开手牌。
        Assert.That(hand.Count, Is.EqualTo(0));
        // 清理测试物体。
        UnityEngine.Object.DestroyImmediate(player);
    }

    // 验证有效方向使用闪避牌会位移、获得闪避无敌并消耗该牌。
    [Test]
    public void TryUseDodge_WhenDirectionIsValid_MovesGrantsInvulnerabilityAndConsumesDodgeCard()
    {
        // 创建隔离的玩家物体。
        GameObject player = new GameObject("DodgeCombatTest");
        // 添加闪避所需的刚体组件。
        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        // 添加生命组件以验证闪避无敌。
        PlayerHealth health = PlayerHealthTestFactory.AddConfigured(player);
        // 查找运行时代码程序集中的战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 断言战斗组件类型存在。
        Assert.That(playerCombatType, Is.Not.Null);
        // 添加受测战斗组件。
        Component combat = player.AddComponent(playerCombatType);
        // 获取并配置手牌。
        HandController hand = GetHand(combat);
        // 只保留一张闪避牌。
        SetCards(hand, CardType.Dodge);
        // 查找带方向参数的闪避牌使用入口。
        MethodInfo tryUseDodge = playerCombatType.GetMethod("TryUseDodge");
        // 断言闪避牌使用入口存在。
        Assert.That(tryUseDodge, Is.Not.Null);
        // 向右尝试使用闪避牌。
        bool consumed = (bool)tryUseDodge.Invoke(combat, new object[] { Vector2.right });
        // 断言闪避牌被消耗。
        Assert.That(consumed, Is.True);
        // 断言玩家向右短距离位移。
        Assert.That(body.position.x, Is.GreaterThan(0f));
        // 断言玩家获得独立的闪避无敌。
        Assert.That(health.IsDodgeInvulnerable, Is.True);
        // 断言闪避牌离开手牌。
        Assert.That(hand.Count, Is.EqualTo(0));
        // 清理测试物体。
        UnityEngine.Object.DestroyImmediate(player);
    }

    // 验证零方向使用闪避牌时保留该牌。
    [Test]
    public void TryUseDodge_WhenDirectionIsZero_RetainsDodgeCard()
    {
        // 创建隔离的玩家物体。
        GameObject player = new GameObject("ZeroDirectionDodgeCombatTest");
        // 添加闪避所需的刚体组件。
        player.AddComponent<Rigidbody2D>();
        // 添加生命组件以满足战斗组件依赖。
        PlayerHealthTestFactory.AddConfigured(player);
        // 查找运行时代码程序集中的战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 断言战斗组件类型存在。
        Assert.That(playerCombatType, Is.Not.Null);
        // 添加受测战斗组件。
        Component combat = player.AddComponent(playerCombatType);
        // 获取并配置手牌。
        HandController hand = GetHand(combat);
        // 只保留一张闪避牌。
        SetCards(hand, CardType.Dodge);
        // 查找带方向参数的闪避牌使用入口。
        MethodInfo tryUseDodge = playerCombatType.GetMethod("TryUseDodge");
        // 断言闪避牌使用入口存在。
        Assert.That(tryUseDodge, Is.Not.Null);
        // 使用零方向尝试闪避。
        bool consumed = (bool)tryUseDodge.Invoke(combat, new object[] { Vector2.zero });
        // 断言闪避牌未被消耗。
        Assert.That(consumed, Is.False);
        // 断言手牌保持不变。
        Assert.That(hand.Count, Is.EqualTo(1));
        // 清理测试物体。
        UnityEngine.Object.DestroyImmediate(player);
    }

    [Test]
    public void HandleCardInput_WhenDodgeIsPressed_UsesTheProvidedMovementDirection()
    {
        GameObject player = new GameObject("ExternalCardInputTest");
        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        PlayerHealthTestFactory.AddConfigured(player);
        PlayerCombat combat = player.AddComponent<PlayerCombat>();
        SetCards(combat.Hand, CardType.Dodge);
        MethodInfo handleCardInput = typeof(PlayerCombat).GetMethod("HandleCardInput");

        Assert.That(handleCardInput, Is.Not.Null);
        handleCardInput.Invoke(combat, new object[] { false, true, false, Vector2.zero, Vector2.right });

        Assert.That(combat.Hand.Count, Is.EqualTo(0));
        Assert.That(body.position.x, Is.GreaterThan(0f));
        UnityEngine.Object.DestroyImmediate(player);
    }

    // 验证静止时闪避会沿最近一次有效移动方向执行。
    [Test]
    public void TryUseDodgeFromMovementInput_WhenStopped_UsesLastMovementDirection()
    {
        // 创建隔离的玩家测试物体。
        GameObject player = new GameObject("LastDirectionDodgeCombatTest");
        // 添加闪避所需的刚体组件。
        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        // 添加闪避所需的生命组件。
        PlayerHealthTestFactory.AddConfigured(player);
        // 查找运行时代码程序集中的战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 断言战斗组件类型存在。
        Assert.That(playerCombatType, Is.Not.Null);
        // 添加受测战斗组件。
        Component combat = player.AddComponent(playerCombatType);
        // 查找按移动输入执行闪避的入口。
        MethodInfo tryUseDodgeFromMovementInput = playerCombatType.GetMethod("TryUseDodgeFromMovementInput", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言该入口存在。
        Assert.That(tryUseDodgeFromMovementInput, Is.Not.Null);
        // 只保留一张闪避牌。
        HandController hand = GetHand(combat);
        SetCards(hand, CardType.Dodge);
        // 先向右移动并闪避，记录最近有效方向。
        bool firstUsed = (bool)tryUseDodgeFromMovementInput.Invoke(combat, new object[] { Vector2.right });
        // 断言首次闪避已生效。
        Assert.That(firstUsed, Is.True);
        // 重置位置并补回一张闪避牌。
        body.position = Vector2.zero;
        SetCards(hand, CardType.Dodge);
        // 静止时再次闪避。
        bool secondUsed = (bool)tryUseDodgeFromMovementInput.Invoke(combat, new object[] { Vector2.zero });
        // 断言静止闪避仍会生效。
        Assert.That(secondUsed, Is.True);
        // 断言静止闪避沿最近一次向右方向位移。
        Assert.That(body.position.x, Is.GreaterThan(0f));
        // 清理临时玩家测试物体。
        UnityEngine.Object.DestroyImmediate(player);
    }

    // 验证本局尚未移动时静止闪避会默认向下执行。
    [Test]
    public void TryUseDodgeFromMovementInput_WhenNeverMoved_DefaultsDownward()
    {
        // 创建隔离的玩家测试物体。
        GameObject player = new GameObject("DefaultDirectionDodgeCombatTest");
        // 添加闪避所需的刚体组件。
        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        // 添加闪避所需的生命组件。
        PlayerHealthTestFactory.AddConfigured(player);
        // 查找运行时代码程序集中的战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 断言战斗组件类型存在。
        Assert.That(playerCombatType, Is.Not.Null);
        // 添加受测战斗组件。
        Component combat = player.AddComponent(playerCombatType);
        // 查找按移动输入执行闪避的入口。
        MethodInfo tryUseDodgeFromMovementInput = playerCombatType.GetMethod("TryUseDodgeFromMovementInput", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言该入口存在。
        Assert.That(tryUseDodgeFromMovementInput, Is.Not.Null);
        // 只保留一张闪避牌。
        SetCards(GetHand(combat), CardType.Dodge);
        // 在从未移动的情况下静止闪避。
        bool used = (bool)tryUseDodgeFromMovementInput.Invoke(combat, new object[] { Vector2.zero });
        // 断言默认方向的闪避已生效。
        Assert.That(used, Is.True);
        // 断言默认方向为屏幕向下。
        Assert.That(body.position.y, Is.LessThan(0f));
        // 清理临时玩家测试物体。
        UnityEngine.Object.DestroyImmediate(player);
    }

    // 验证有效方向使用攻击牌会生成投射物并消耗该牌。
    [Test]
    public void TryUseAttack_WhenDirectionIsValid_SpawnsProjectileAndConsumesAttackCard()
    {
        // 创建隔离的玩家物体。
        GameObject player = new GameObject("AttackCombatTest");
        // 添加生命组件以满足战斗组件依赖。
        PlayerHealthTestFactory.AddConfigured(player);
        // 查找运行时代码程序集中的战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 断言战斗组件类型存在。
        Assert.That(playerCombatType, Is.Not.Null);
        // 添加受测战斗组件。
        Component combat = player.AddComponent(playerCombatType);
        // 查找运行时代码程序集中的玩家投射物类型。
        Type projectileType = Type.GetType("PlayerProjectile, LastPosition.Runtime");
        // 断言玩家投射物类型存在。
        Assert.That(projectileType, Is.Not.Null);
        // 创建仅供本测试实例化的投射物模板。
        GameObject projectileTemplate = new GameObject("PlayerProjectileTemplate");
        // 添加受测投射物组件。
        Component projectilePrefab = projectileTemplate.AddComponent(projectileType);
        // 将投射物模板注入受测战斗组件。
        SetProjectilePrefab(combat, projectilePrefab);
        // 获取并配置手牌。
        HandController hand = GetHand(combat);
        // 只保留一张攻击牌。
        SetCards(hand, CardType.Attack);
        // 查找带方向参数的攻击牌使用入口。
        MethodInfo tryUseAttack = playerCombatType.GetMethod("TryUseAttack");
        // 断言攻击牌使用入口存在。
        Assert.That(tryUseAttack, Is.Not.Null);
        // 记录使用攻击牌前的投射物数量。
        int projectileCountBefore = UnityEngine.Object.FindObjectsOfType(projectileType).Length;
        // 向右尝试使用攻击牌。
        bool consumed = (bool)tryUseAttack.Invoke(combat, new object[] { Vector2.right });
        // 查找新生成的投射物。
        Component spawnedProjectile = FindSpawnedProjectile(projectileType, projectilePrefab);
        // 断言攻击牌被消耗。
        Assert.That(consumed, Is.True);
        // 断言投射物数量增加一枚。
        Assert.That(UnityEngine.Object.FindObjectsOfType(projectileType).Length, Is.EqualTo(projectileCountBefore + 1));
        // 断言已找到新生成的投射物。
        Assert.That(spawnedProjectile, Is.Not.Null);
        // 清理新生成的投射物。
        UnityEngine.Object.DestroyImmediate(spawnedProjectile.gameObject);
        // 清理投射物模板。
        UnityEngine.Object.DestroyImmediate(projectileTemplate);
        // 清理测试物体。
        UnityEngine.Object.DestroyImmediate(player);
    }

    // 验证零方向使用攻击牌时保留该牌。
    [Test]
    public void TryUseAttack_WhenDirectionIsZero_RetainsAttackCard()
    {
        // 创建隔离的玩家物体。
        GameObject player = new GameObject("ZeroDirectionAttackCombatTest");
        // 添加生命组件以满足战斗组件依赖。
        PlayerHealthTestFactory.AddConfigured(player);
        // 查找运行时代码程序集中的战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 断言战斗组件类型存在。
        Assert.That(playerCombatType, Is.Not.Null);
        // 添加受测战斗组件。
        Component combat = player.AddComponent(playerCombatType);
        // 获取并配置手牌。
        HandController hand = GetHand(combat);
        // 只保留一张攻击牌。
        SetCards(hand, CardType.Attack);
        // 查找带方向参数的攻击牌使用入口。
        MethodInfo tryUseAttack = playerCombatType.GetMethod("TryUseAttack");
        // 断言攻击牌使用入口存在。
        Assert.That(tryUseAttack, Is.Not.Null);
        // 使用零方向尝试攻击。
        bool consumed = (bool)tryUseAttack.Invoke(combat, new object[] { Vector2.zero });
        // 断言攻击牌未被消耗。
        Assert.That(consumed, Is.False);
        // 断言手牌保持不变。
        Assert.That(hand.Count, Is.EqualTo(1));
        // 清理测试物体。
        UnityEngine.Object.DestroyImmediate(player);
    }

    // 验证恢复牌的 Value 会决定本次实际恢复的生命值。
    [Test]
    public void TryUseHeal_UsesConfiguredCardValue()
    {
        // 创建隔离的玩家测试物体。
        GameObject player = new GameObject("ConfiguredHealValueCombatTest");
        // 添加生命组件并保留引用。
        PlayerHealth health = PlayerHealthTestFactory.AddConfigured(player);
        // 造成伤害以允许恢复牌生效。
        health.TryTakeDamage(40);
        // 查找运行时战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 断言战斗组件类型存在。
        Assert.That(playerCombatType, Is.Not.Null);
        // 添加受测战斗组件。
        Component combat = player.AddComponent(playerCombatType);
        // 创建本测试专用的恢复牌配置。
        CardDefinition healCard = ScriptableObject.CreateInstance<CardDefinition>();
        // 配置恢复牌的数值。
        SetCardValue(healCard, 17f);
        // 将恢复牌配置注入战斗组件。
        SetCardDefinition(combat, "healCardDefinition", healCard);
        // 只保留一张恢复牌。
        SetCards(GetHand(combat), CardType.Heal);
        // 使用恢复牌。
        bool consumed = (bool)playerCombatType.GetMethod("TryUseHeal").Invoke(combat, null);
        // 断言恢复牌已生效。
        Assert.That(consumed, Is.True);
        // 断言恢复量等于配置的恢复牌数值。
        Assert.That(health.CurrentHealth, Is.EqualTo(77));
        // 清理测试专用的恢复牌配置。
        UnityEngine.Object.DestroyImmediate(healCard);
        // 清理测试物体。
        UnityEngine.Object.DestroyImmediate(player);
    }

    // 验证闪避牌的 Value 会决定无碰撞环境中的位移距离。
    [Test]
    public void TryUseDodge_UsesConfiguredCardValue()
    {
        // 创建隔离的玩家测试物体。
        GameObject player = new GameObject("ConfiguredDodgeValueCombatTest");
        // 添加闪避所需的刚体组件。
        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        // 添加闪避所需的生命组件。
        PlayerHealthTestFactory.AddConfigured(player);
        // 查找运行时战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 断言战斗组件类型存在。
        Assert.That(playerCombatType, Is.Not.Null);
        // 添加受测战斗组件。
        Component combat = player.AddComponent(playerCombatType);
        // 创建本测试专用的闪避牌配置。
        CardDefinition dodgeCard = ScriptableObject.CreateInstance<CardDefinition>();
        // 配置闪避牌的位移数值。
        SetCardValue(dodgeCard, 4.5f);
        // 将闪避牌配置注入战斗组件。
        SetCardDefinition(combat, "dodgeCardDefinition", dodgeCard);
        // 只保留一张闪避牌。
        SetCards(GetHand(combat), CardType.Dodge);
        // 向右使用闪避牌。
        bool consumed = (bool)playerCombatType.GetMethod("TryUseDodge").Invoke(combat, new object[] { Vector2.right });
        // 断言闪避牌已生效。
        Assert.That(consumed, Is.True);
        // 断言位移距离等于配置的闪避牌数值。
        Assert.That(body.position.x, Is.EqualTo(4.5f).Within(0.001f));
        // 清理测试专用的闪避牌配置。
        UnityEngine.Object.DestroyImmediate(dodgeCard);
        // 清理测试物体。
        UnityEngine.Object.DestroyImmediate(player);
    }

    // 验证攻击牌的 Value 会决定新投射物的伤害。
    [Test]
    public void TryUseAttack_UsesConfiguredCardValue()
    {
        // 创建隔离的玩家测试物体。
        GameObject player = new GameObject("ConfiguredAttackValueCombatTest");
        // 添加战斗组件所需的生命组件。
        PlayerHealthTestFactory.AddConfigured(player);
        // 查找运行时战斗组件类型。
        Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
        // 查找运行时投射物组件类型。
        Type projectileType = Type.GetType("PlayerProjectile, LastPosition.Runtime");
        // 断言受测类型均存在。
        Assert.That(playerCombatType, Is.Not.Null);
        Assert.That(projectileType, Is.Not.Null);
        // 添加受测战斗组件。
        Component combat = player.AddComponent(playerCombatType);
        // 创建测试用投射物模板。
        GameObject projectileTemplate = new GameObject("ConfiguredDamageProjectileTemplate");
        // 添加投射物组件。
        Component projectilePrefab = projectileTemplate.AddComponent(projectileType);
        // 注入测试用投射物模板。
        SetProjectilePrefab(combat, projectilePrefab);
        // 创建本测试专用的攻击牌配置。
        CardDefinition attackCard = ScriptableObject.CreateInstance<CardDefinition>();
        // 配置攻击牌的伤害数值。
        SetCardValue(attackCard, 37f);
        // 将攻击牌配置注入战斗组件。
        SetCardDefinition(combat, "attackCardDefinition", attackCard);
        // 只保留一张攻击牌。
        SetCards(GetHand(combat), CardType.Attack);
        // 向右使用攻击牌。
        bool consumed = (bool)playerCombatType.GetMethod("TryUseAttack").Invoke(combat, new object[] { Vector2.right });
        // 查找新生成的投射物。
        Component spawnedProjectile = FindSpawnedProjectile(projectileType, projectilePrefab);
        // 断言攻击牌已生效并生成投射物。
        Assert.That(consumed, Is.True);
        Assert.That(spawnedProjectile, Is.Not.Null);
        // 读取投射物实际伤害。
        int damage = (int)projectileType.GetProperty("Damage").GetValue(spawnedProjectile);
        // 断言投射物伤害等于配置的攻击牌数值。
        Assert.That(damage, Is.EqualTo(37));
        // 清理新生成的投射物。
        UnityEngine.Object.DestroyImmediate(spawnedProjectile.gameObject);
        // 清理测试用攻击牌配置。
        UnityEngine.Object.DestroyImmediate(attackCard);
        // 清理测试用投射物模板。
        UnityEngine.Object.DestroyImmediate(projectileTemplate);
        // 清理测试物体。
        UnityEngine.Object.DestroyImmediate(player);
    }

    [Test]
    public void TryUseAttack_WithMultiShotImprint_SpawnsConfiguredProjectilesWithScaledDamage()
    {
        GameObject player = new GameObject("MultiShotImprintCombatTest");
        GameObject projectileTemplate = new GameObject("MultiShotProjectileTemplate");
        CardDefinition attackCard = ScriptableObject.CreateInstance<CardDefinition>();
        CardImprintDefinitionAsset imprint = null;
        try
        {
            PlayerHealthTestFactory.AddConfigured(player);
            Component imprints = player.AddComponent(Type.GetType("PlayerImprintCollection, LastPosition.Runtime"));
            Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
            Type projectileType = Type.GetType("PlayerProjectile, LastPosition.Runtime");
            Assert.That(playerCombatType, Is.Not.Null);
            Assert.That(projectileType, Is.Not.Null);
            Component combat = player.AddComponent(playerCombatType);
            Component projectilePrefab = projectileTemplate.AddComponent(projectileType);
            SetProjectilePrefab(combat, projectilePrefab);
            SetCardValue(attackCard, 20f);
            SetCardDefinition(combat, "attackCardDefinition", attackCard);
            imprint = ScriptableObject.CreateInstance<CardImprintDefinitionAsset>();
            SetField(imprint, "imprintId", "AttackOverbearing");
            SetField(imprint, "cardId", "attack");
            SetField(imprint, "grantedTagValues", new[] { "MultiShot" });
            SetField(imprint, "parameters", new[]
            {
                CreateImprintParameter("shotCount", 3f),
                CreateImprintParameter("damagePerShotMultiplier", 0.7f)
            });
            object collection = imprints.GetType().GetProperty("Collection").GetValue(imprints);
            object definition = imprint.GetType().GetMethod("CreateDefinition").Invoke(imprint, null);
            Assert.That((bool)collection.GetType().GetMethod("TryAdd").Invoke(collection, new[] { definition }), Is.True);
            SetCards(GetHand(combat), CardType.Attack);
            int projectileCountBefore = UnityEngine.Object.FindObjectsOfType(projectileType).Length;

            bool consumed = (bool)playerCombatType.GetMethod("TryUseAttack").Invoke(combat, new object[] { Vector2.right });
            Component[] spawned = FindSpawnedProjectiles(projectileType, projectilePrefab);

            Assert.That(consumed, Is.True);
            Assert.That(UnityEngine.Object.FindObjectsOfType(projectileType).Length, Is.EqualTo(projectileCountBefore + 3));
            Assert.That(spawned, Has.Length.EqualTo(3));
            foreach (Component projectile in spawned)
            {
                Assert.That((int)projectileType.GetProperty("Damage").GetValue(projectile), Is.EqualTo(14));
            }
        }
        finally
        {
            foreach (PlayerProjectile projectile in UnityEngine.Object.FindObjectsOfType<PlayerProjectile>())
            {
                if (projectile != null && projectile.gameObject != projectileTemplate)
                {
                    UnityEngine.Object.DestroyImmediate(projectile.gameObject);
                }
            }

            UnityEngine.Object.DestroyImmediate(imprint);
            UnityEngine.Object.DestroyImmediate(attackCard);
            UnityEngine.Object.DestroyImmediate(projectileTemplate);
            UnityEngine.Object.DestroyImmediate(player);
        }
    }

    [Test]
    public void TryUseAttack_WithFanSectorImprint_DamagesEnemiesInsideConfiguredSector()
    {
        GameObject player = new GameObject("FanSectorImprintCombatTest");
        GameObject projectileTemplate = new GameObject("FanSectorProjectileTemplate");
        GameObject forwardEnemy = new GameObject("FanSectorForwardEnemy");
        GameObject sideEnemy = new GameObject("FanSectorSideEnemy");
        CardDefinition attackCard = ScriptableObject.CreateInstance<CardDefinition>();
        CardImprintDefinitionAsset imprint = ScriptableObject.CreateInstance<CardImprintDefinitionAsset>();
        try
        {
            PlayerHealthTestFactory.AddConfigured(player);
            Component imprints = player.AddComponent(Type.GetType("PlayerImprintCollection, LastPosition.Runtime"));
            Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
            Type projectileType = Type.GetType("PlayerProjectile, LastPosition.Runtime");
            Type enemyHealthType = Type.GetType("EnemyHealth, LastPosition.Runtime");
            Assert.That(playerCombatType, Is.Not.Null);
            Assert.That(projectileType, Is.Not.Null);
            Assert.That(enemyHealthType, Is.Not.Null);
            Component combat = player.AddComponent(playerCombatType);
            Component projectilePrefab = projectileTemplate.AddComponent(projectileType);
            SetProjectilePrefab(combat, projectilePrefab);
            SetCardValue(attackCard, 20f);
            SetCardDefinition(combat, "attackCardDefinition", attackCard);
            SetField(imprint, "imprintId", "AttackFanSector");
            SetField(imprint, "cardId", "attack");
            SetField(imprint, "grantedTagValues", new[] { "AOE_FanSector" });
            SetField(imprint, "parameters", new[]
            {
                CreateImprintParameter("angle", 90f),
                CreateImprintParameter("penetration", 99f)
            });
            object collection = imprints.GetType().GetProperty("Collection").GetValue(imprints);
            object definition = imprint.GetType().GetMethod("CreateDefinition").Invoke(imprint, null);
            Assert.That((bool)collection.GetType().GetMethod("TryAdd").Invoke(collection, new[] { definition }), Is.True);
            forwardEnemy.transform.position = new Vector2(2f, 0f);
            sideEnemy.transform.position = new Vector2(0f, 2f);
            forwardEnemy.AddComponent<CircleCollider2D>();
            sideEnemy.AddComponent<CircleCollider2D>();
            Component forwardHealth = forwardEnemy.AddComponent(enemyHealthType);
            Component sideHealth = sideEnemy.AddComponent(enemyHealthType);
            SetField(forwardHealth, "maxHealth", 30);
            SetField(forwardHealth, "currentHealth", 30);
            SetField(sideHealth, "maxHealth", 30);
            SetField(sideHealth, "currentHealth", 30);
            SetCards(GetHand(combat), CardType.Attack);

            bool consumed = (bool)playerCombatType.GetMethod("TryUseAttack").Invoke(combat, new object[] { Vector2.right });

            Assert.That(consumed, Is.True);
            Assert.That((int)enemyHealthType.GetProperty("CurrentHealth").GetValue(forwardHealth), Is.EqualTo(10));
            Assert.That((int)enemyHealthType.GetProperty("CurrentHealth").GetValue(sideHealth), Is.EqualTo(30));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(imprint);
            UnityEngine.Object.DestroyImmediate(attackCard);
            UnityEngine.Object.DestroyImmediate(projectileTemplate);
            UnityEngine.Object.DestroyImmediate(forwardEnemy);
            UnityEngine.Object.DestroyImmediate(sideEnemy);
            UnityEngine.Object.DestroyImmediate(player);
        }
    }
    [Test]
    public void TryUseAttack_WithOnKillHealImprint_RestoresConfiguredHealthWhenProjectileKills()
    {
        GameObject player = new GameObject("OnKillHealImprintCombatTest");
        GameObject projectileTemplate = new GameObject("OnKillHealProjectileTemplate");
        GameObject enemy = new GameObject("OnKillHealEnemy");
        CardDefinition attackCard = ScriptableObject.CreateInstance<CardDefinition>();
        CardImprintDefinitionAsset imprint = ScriptableObject.CreateInstance<CardImprintDefinitionAsset>();
        try
        {
            PlayerHealth playerHealth = PlayerHealthTestFactory.AddConfigured(player);
            playerHealth.TryTakeDamage(40);
            Component imprints = player.AddComponent(Type.GetType("PlayerImprintCollection, LastPosition.Runtime"));
            Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
            Type projectileType = Type.GetType("PlayerProjectile, LastPosition.Runtime");
            Type enemyHealthType = Type.GetType("EnemyHealth, LastPosition.Runtime");
            Component combat = player.AddComponent(playerCombatType);
            Component projectilePrefab = projectileTemplate.AddComponent(projectileType);
            SetProjectilePrefab(combat, projectilePrefab);
            SetCardValue(attackCard, 20f);
            SetCardDefinition(combat, "attackCardDefinition", attackCard);
            SetField(imprint, "imprintId", "AttackVampire");
            SetField(imprint, "cardId", "attack");
            SetField(imprint, "grantedTagValues", new[] { "OnKillHeal" });
            SetField(imprint, "parameters", new[] { CreateImprintParameter("healRatio", 0.05f) });
            object collection = imprints.GetType().GetProperty("Collection").GetValue(imprints);
            object definition = imprint.GetType().GetMethod("CreateDefinition").Invoke(imprint, null);
            Assert.That((bool)collection.GetType().GetMethod("TryAdd").Invoke(collection, new[] { definition }), Is.True);
            Component enemyHealth = enemy.AddComponent(enemyHealthType);
            CircleCollider2D enemyCollider = enemy.AddComponent<CircleCollider2D>();
            SetField(enemyHealth, "maxHealth", 20);
            SetField(enemyHealth, "currentHealth", 20);
            SetCards(GetHand(combat), CardType.Attack);

            Assert.That((bool)playerCombatType.GetMethod("TryUseAttack").Invoke(combat, new object[] { Vector2.right }), Is.True);
            Component projectile = FindSpawnedProjectile(projectileType, projectilePrefab);
            Assert.That(projectile, Is.Not.Null);
            MethodInfo handleImpact = projectileType.GetMethod("HandleImpact", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That((bool)handleImpact.Invoke(projectile, new object[] { enemyCollider }), Is.True);

            Assert.That(playerHealth.CurrentHealth, Is.EqualTo(65));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(imprint);
            UnityEngine.Object.DestroyImmediate(attackCard);
            UnityEngine.Object.DestroyImmediate(projectileTemplate);
            UnityEngine.Object.DestroyImmediate(enemy);
            UnityEngine.Object.DestroyImmediate(player);
        }
    }
    [Test]
    public void TryUseChargedAttack_WithChargeableImprint_UsesChargeDurationToScaleDamage()
    {
        GameObject player = new GameObject("ChargeableImprintCombatTest");
        GameObject projectileTemplate = new GameObject("ChargeableProjectileTemplate");
        CardDefinition attackCard = ScriptableObject.CreateInstance<CardDefinition>();
        CardImprintDefinitionAsset imprint = ScriptableObject.CreateInstance<CardImprintDefinitionAsset>();
        try
        {
            PlayerHealthTestFactory.AddConfigured(player);
            Component imprints = player.AddComponent(Type.GetType("PlayerImprintCollection, LastPosition.Runtime"));
            Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
            Type projectileType = Type.GetType("PlayerProjectile, LastPosition.Runtime");
            Component combat = player.AddComponent(playerCombatType);
            Component projectilePrefab = projectileTemplate.AddComponent(projectileType);
            SetProjectilePrefab(combat, projectilePrefab);
            SetCardValue(attackCard, 20f);
            SetCardDefinition(combat, "attackCardDefinition", attackCard);
            SetField(imprint, "imprintId", "AttackBurningRage");
            SetField(imprint, "cardId", "attack");
            SetField(imprint, "grantedTagValues", new[] { "Chargeable" });
            SetField(imprint, "parameters", new[]
            {
                CreateImprintParameter("chargeMinDuration", 0.2f),
                CreateImprintParameter("chargeMaxDuration", 1.2f),
                CreateImprintParameter("chargedDamageMultiplier", 1.5f)
            });
            object collection = imprints.GetType().GetProperty("Collection").GetValue(imprints);
            object definition = imprint.GetType().GetMethod("CreateDefinition").Invoke(imprint, null);
            Assert.That((bool)collection.GetType().GetMethod("TryAdd").Invoke(collection, new[] { definition }), Is.True);
            SetCards(GetHand(combat), CardType.Attack);
            MethodInfo tryUseChargedAttack = playerCombatType.GetMethod("TryUseChargedAttack");
            Assert.That(tryUseChargedAttack, Is.Not.Null);

            Assert.That((bool)tryUseChargedAttack.Invoke(combat, new object[] { Vector2.right, 1.2f }), Is.True);
            Component projectile = FindSpawnedProjectile(projectileType, projectilePrefab);

            Assert.That((int)projectileType.GetProperty("Damage").GetValue(projectile), Is.EqualTo(30));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(imprint);
            UnityEngine.Object.DestroyImmediate(attackCard);
            UnityEngine.Object.DestroyImmediate(projectileTemplate);
            UnityEngine.Object.DestroyImmediate(player);
        }
    }
    [Test]
    public void StartAttackCharge_WithChargeableImprint_ReportsConfiguredMoveSpeedMultiplier()
    {
        GameObject player = new GameObject("ChargeMoveSpeedImprintCombatTest");
        GameObject projectileTemplate = new GameObject("ChargeMoveSpeedProjectileTemplate");
        CardImprintDefinitionAsset imprint = ScriptableObject.CreateInstance<CardImprintDefinitionAsset>();
        try
        {
            PlayerHealthTestFactory.AddConfigured(player);
            Component imprints = player.AddComponent(Type.GetType("PlayerImprintCollection, LastPosition.Runtime"));
            Type playerCombatType = Type.GetType("PlayerCombat, LastPosition.Runtime");
            Component combat = player.AddComponent(playerCombatType);
            SetProjectilePrefab(combat, projectileTemplate.AddComponent(Type.GetType("PlayerProjectile, LastPosition.Runtime")));
            SetField(imprint, "imprintId", "AttackBurningRage");
            SetField(imprint, "cardId", "attack");
            SetField(imprint, "grantedTagValues", new[] { "Chargeable" });
            SetField(imprint, "parameters", new[] { CreateImprintParameter("chargeMoveSpeedMultiplier", 0.8f) });
            object collection = imprints.GetType().GetProperty("Collection").GetValue(imprints);
            object definition = imprint.GetType().GetMethod("CreateDefinition").Invoke(imprint, null);
            Assert.That((bool)collection.GetType().GetMethod("TryAdd").Invoke(collection, new[] { definition }), Is.True);
            MethodInfo startAttackCharge = playerCombatType.GetMethod("StartAttackCharge", BindingFlags.Instance | BindingFlags.NonPublic);
            PropertyInfo moveSpeedMultiplier = playerCombatType.GetProperty("MoveSpeedMultiplier");
            Assert.That(startAttackCharge, Is.Not.Null);
            Assert.That(moveSpeedMultiplier, Is.Not.Null);

            startAttackCharge.Invoke(combat, null);

            Assert.That((float)moveSpeedMultiplier.GetValue(combat), Is.EqualTo(0.8f));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(imprint);
            UnityEngine.Object.DestroyImmediate(projectileTemplate);
            UnityEngine.Object.DestroyImmediate(player);
        }
    }
    private static Component[] FindSpawnedProjectiles(Type projectileType, Component projectilePrefab)
    {
        var spawned = new List<Component>();
        foreach (UnityEngine.Object item in UnityEngine.Object.FindObjectsOfType(projectileType))
        {
            Component projectile = item as Component;
            if (projectile != null && projectile != projectilePrefab)
            {
                spawned.Add(projectile);
            }
        }

        return spawned.ToArray();
    }
    // 获取战斗组件持有的手牌控制器。
    private static HandController GetHand(Component combat)
    {
        // 查找手牌属性。
        PropertyInfo handProperty = combat.GetType().GetProperty("Hand");
        // 断言手牌属性存在。
        Assert.That(handProperty, Is.Not.Null);
        // 返回战斗组件持有的手牌。
        return (HandController)handProperty.GetValue(combat);
    }

    // 将测试手牌替换为指定类型序列。
    private static void SetCards(HandController hand, params CardType[] cardTypes)
    {
        hand.Restore(cardTypes);
    }

    // 将投射物模板注入战斗组件。
    private static void SetProjectilePrefab(Component combat, Component projectilePrefab)
    {
        // 查找战斗组件的投射物模板字段。
        FieldInfo projectilePrefabField = combat.GetType().GetField("projectilePrefab", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言投射物模板字段存在。
        Assert.That(projectilePrefabField, Is.Not.Null);
        // 写入测试投射物模板。
        projectilePrefabField.SetValue(combat, projectilePrefab);
    }

    private static CardImprintParameterEntry CreateImprintParameter(string key, float value)
    {
        CardImprintParameterEntry parameter = new CardImprintParameterEntry();
        SetField(parameter, "key", key);
        SetField(parameter, "value", value);
        return parameter;
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"缺少字段 {fieldName}");
        field.SetValue(target, value);
    }
    // 将指定卡牌配置注入战斗组件的私有字段。
    private static void SetCardDefinition(Component combat, string fieldName, CardDefinition cardDefinition)
    {
        // 查找指定的卡牌配置字段。
        FieldInfo cardDefinitionField = combat.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言卡牌配置字段存在。
        Assert.That(cardDefinitionField, Is.Not.Null);
        // 注入测试专用的卡牌配置。
        cardDefinitionField.SetValue(combat, cardDefinition);
    }

    // 设置测试专用卡牌配置的数值字段。
    private static void SetCardValue(CardDefinition cardDefinition, float value)
    {
        // 查找卡牌配置的数值字段。
        FieldInfo valueField = typeof(CardDefinition).GetField("value", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言卡牌配置数值字段存在。
        Assert.That(valueField, Is.Not.Null);
        // 写入本测试需要的数值。
        valueField.SetValue(cardDefinition, value);
    }

    // 从场景对象中查找新生成的投射物。
    private static Component FindSpawnedProjectile(Type projectileType, Component projectilePrefab)
    {
        // 遍历当前所有同类型投射物。
        foreach (UnityEngine.Object item in UnityEngine.Object.FindObjectsOfType(projectileType))
        {
            // 将对象转换为组件。
            Component projectile = item as Component;
            // 返回不是模板本身的投射物实例。
            if (projectile != null && projectile != projectilePrefab)
            {
                // 找到新生成的投射物。
                return projectile;
            }
        }

        // 没有找到新生成的投射物。
        return null;
    }

    // 断言指定私有字段可显示在 Inspector。
    private static void AssertSerializedField(Type type, string fieldName)
    {
        // 查找指定私有字段。
        FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言字段存在。
        Assert.That(field, Is.Not.Null);
        // 断言字段带有 Unity 序列化标记。
        Assert.That(field.GetCustomAttribute<SerializeField>(), Is.Not.Null);
    }
}
