// 引入反射类型，用于先验证尚未实现的手牌控制器接口。
using System;
// 引入泛型只读列表接口。
using System.Collections.Generic;
// 引入反射工具以配置测试卡牌资产。
using System.Reflection;
using LastPosition.Application.Cards;
// 引入 NUnit 断言工具。
using NUnit.Framework;
// 引入 Unity 临时资产创建工具。
using UnityEngine;

// 定义手牌控制器的 EditMode 测试。
public class HandControllerTests
{
    [Test]
    public void HandController_ImplementsTheApplicationHandPort()
    {
        var controller = new HandController();

        Assert.That(controller, Is.AssignableTo<IHandCardPort>());
    }

    // 验证使用牌只移除第一张匹配类型的手牌。
    [Test]
    public void TryUse_RemovesMatchingCardAndRetainsHandWhenMissing()
    {
        // 创建手牌控制器。
        HandController handController = new HandController();
        // 发放初始手牌。
        handController.Reset();
        // 记录第一张手牌的类型。
        CardType cardToUse = handController.Cards[0];
        // 通过反射查找按类别使用手牌的入口。
        var tryUse = typeof(HandController).GetMethod("TryUse", new[] { typeof(CardType) });
        // 断言使用入口存在。
        Assert.That(tryUse, Is.Not.Null);
        // 使用第一张匹配类型的手牌。
        bool consumed = (bool)tryUse.Invoke(handController, new object[] { cardToUse });
        // 断言匹配牌被消耗。
        Assert.That(consumed, Is.True);
        // 断言手牌数量减少一张。
        Assert.That(handController.Count, Is.EqualTo(1));
        // 尝试使用不存在的枚举值。
        bool missingCardConsumed = (bool)tryUse.Invoke(handController, new object[] { (CardType)99 });
        // 断言不存在的牌不会被消耗。
        Assert.That(missingCardConsumed, Is.False);
        // 断言不存在的牌不会改变现有手牌。
        Assert.That(handController.Count, Is.EqualTo(1));
    }

    // 验证重置与时间推进遵循发牌上限。
    [Test]
    public void ResetAndTick_DealsUpToHandLimit()
    {
        // 查找运行时程序集中的手牌控制器。
        Type handControllerType = Type.GetType("HandController, LastPosition.Runtime");
        // 断言手牌控制器存在。
        Assert.That(handControllerType, Is.Not.Null);
        // 创建手牌控制器实例。
        object handController = Activator.CreateInstance(handControllerType);
        // 查找战斗重置入口。
        var reset = handControllerType.GetMethod("Reset");
        // 断言战斗重置入口存在。
        Assert.That(reset, Is.Not.Null);
        // 查找时间推进入口。
        var tick = handControllerType.GetMethod("Tick");
        // 断言时间推进入口存在。
        Assert.That(tick, Is.Not.Null);
        // 查找当前手牌数量属性。
        var count = handControllerType.GetProperty("Count");
        // 断言当前手牌数量属性存在。
        Assert.That(count, Is.Not.Null);
        // 重置战斗并发放初始手牌。
        reset.Invoke(handController, null);
        // 断言开场获得两张手牌。
        Assert.That((int)count.GetValue(handController), Is.EqualTo(2));
        // 推进两秒以补充一张手牌。
        tick.Invoke(handController, new object[] { 2f });
        // 断言两秒后获得第三张手牌。
        Assert.That((int)count.GetValue(handController), Is.EqualTo(3));
        // 推进四秒以补满剩余两张手牌。
        tick.Invoke(handController, new object[] { 4f });
        // 断言手牌数量不会超过五张。
        Assert.That((int)count.GetValue(handController), Is.EqualTo(5));
        // 在满手时继续推进时间。
        tick.Invoke(handController, new object[] { 2f });
        // 断言满手时停止发牌。
        Assert.That((int)count.GetValue(handController), Is.EqualTo(5));
        // 再次重置战斗。
        reset.Invoke(handController, null);
        // 断言重置后回到两张初始牌。
        Assert.That((int)count.GetValue(handController), Is.EqualTo(2));
    }

    // 验证补牌进度在未满手时递增，并在满手时归零。
    [Test]
    public void Tick_ReportsDrawProgressAndHidesItAtHandLimit()
    {
        // 查找运行时程序集中的手牌控制器类型。
        Type handControllerType = Type.GetType("HandController, LastPosition.Runtime");
        // 断言手牌控制器类型存在。
        Assert.That(handControllerType, Is.Not.Null);
        // 查找尚未实现的满手状态属性。
        var isAtHandLimit = handControllerType.GetProperty("IsAtHandLimit");
        // 断言满手状态属性存在。
        Assert.That(isAtHandLimit, Is.Not.Null);
        // 查找尚未实现的补牌进度属性。
        var drawProgress01 = handControllerType.GetProperty("DrawProgress01");
        // 断言补牌进度属性存在。
        Assert.That(drawProgress01, Is.Not.Null);
        // 创建独立的手牌控制器实例。
        object hand = Activator.CreateInstance(handControllerType);
        // 查找重置手牌入口。
        var reset = handControllerType.GetMethod("Reset");
        // 断言重置手牌入口存在。
        Assert.That(reset, Is.Not.Null);
        // 查找推进补牌计时的入口。
        var tick = handControllerType.GetMethod("Tick");
        // 断言推进补牌计时的入口存在。
        Assert.That(tick, Is.Not.Null);
        // 发放初始两张手牌并重置补牌计时。
        reset.Invoke(hand, null);

        // 断言初始手牌尚未达到上限。
        Assert.That((bool)isAtHandLimit.GetValue(hand), Is.False);
        // 断言初始补牌进度为零。
        Assert.That((float)drawProgress01.GetValue(hand), Is.EqualTo(0f));

        // 推进一个补牌周期的一半时间。
        tick.Invoke(hand, new object[] { 1f });

        // 断言补牌进度推进到一半。
        Assert.That((float)drawProgress01.GetValue(hand), Is.EqualTo(0.5f));

        // 推进足够时间以填满剩余手牌。
        tick.Invoke(hand, new object[] { 8f });

        // 断言手牌达到固定上限。
        Assert.That((bool)isAtHandLimit.GetValue(hand), Is.True);
        // 断言满手时不再显示下一张补牌进度。
        Assert.That((float)drawProgress01.GetValue(hand), Is.EqualTo(0f));
    }

    // 验证配置后的补牌间隔和卡牌权重会真实影响手牌。
    [Test]
    public void Configure_UsesCardDefinitionWeightsAndDrawInterval()
    {
        // 创建三张可独立配置的临时卡牌资产。
        CardDefinition attack = CreateCardDefinition(CardType.Attack, 1f);
        CardDefinition dodge = CreateCardDefinition(CardType.Dodge, 0f);
        CardDefinition heal = CreateCardDefinition(CardType.Heal, 0f);
        // 创建待配置的手牌控制器。
        HandController hand = new HandController();
        // 查找尚未实现的可配置入口。
        MethodInfo configure = typeof(HandController).GetMethod("Configure");
        // 断言可配置入口存在。
        Assert.That(configure, Is.Not.Null);
        // 传入一张初始牌、三张上限、半秒补牌和仅攻击牌有效的权重。
        configure.Invoke(hand, new object[] { 1, 3, 0.5f, new List<CardDefinition> { attack, dodge, heal }, new System.Random(7) });
        // 重置后按配置发放初始牌。
        hand.Reset();
        // 断言初始手牌数量采用配置值。
        Assert.That(hand.Count, Is.EqualTo(1));
        // 断言零权重牌不会被抽取。
        Assert.That(hand.Cards[0], Is.EqualTo(CardType.Attack));
        // 推进一个配置后的补牌间隔。
        hand.Tick(0.5f);
        // 断言补牌间隔采用配置值。
        Assert.That(hand.Count, Is.EqualTo(2));
        // 断言补到的牌仍为唯一正权重攻击牌。
        Assert.That(hand.Cards[1], Is.EqualTo(CardType.Attack));
        // 清理临时卡牌资产。
        DestroyCardDefinitions(attack, dodge, heal);
    }

    // 验证全零权重不会覆盖上一次可发牌配置。
    [Test]
    public void Configure_WhenAllWeightsAreZero_RetainsLastValidWeights()
    {
        // 创建一张正权重攻击牌与两张零权重牌。
        CardDefinition attack = CreateCardDefinition(CardType.Attack, 1f);
        CardDefinition dodge = CreateCardDefinition(CardType.Dodge, 0f);
        CardDefinition heal = CreateCardDefinition(CardType.Heal, 0f);
        // 创建待配置的手牌控制器。
        HandController hand = new HandController();
        // 查找尚未实现的可配置入口。
        MethodInfo configure = typeof(HandController).GetMethod("Configure");
        // 断言可配置入口存在。
        Assert.That(configure, Is.Not.Null);
        // 先写入唯一有效的攻击牌权重配置。
        configure.Invoke(hand, new object[] { 1, 3, 1f, new List<CardDefinition> { attack, dodge, heal }, new System.Random(11) });
        // 将三张牌的权重全部改为零。
        SetCardWeight(attack, 0f);
        // 再次应用全零权重配置。
        configure.Invoke(hand, new object[] { 1, 3, 1f, new List<CardDefinition> { attack, dodge, heal }, new System.Random(13) });
        // 从全零配置重置手牌。
        hand.Reset();
        // 断言仍可发放一张牌而不发生死锁。
        Assert.That(hand.Count, Is.EqualTo(1));
        // 断言沿用上一次有效的攻击牌权重。
        Assert.That(hand.Cards[0], Is.EqualTo(CardType.Attack));
        // 清理临时卡牌资产。
        DestroyCardDefinitions(attack, dodge, heal);
    }

    [Test]
    public void Restore_WhenBaseCardTypesAreProvided_UpdatesTheHandInOrder()
    {
        HandController hand = new HandController();
        MethodInfo restore = typeof(HandController).GetMethod("Restore", new[] { typeof(IReadOnlyList<CardType>) });

        Assert.That(restore, Is.Not.Null);
        restore.Invoke(hand, new object[] { new[] { CardType.Dodge, CardType.Attack } });

        CollectionAssert.AreEqual(new[] { CardType.Dodge, CardType.Attack }, hand.Cards);
    }

    // 创建指定类型和权重的临时卡牌资产。
    private static CardDefinition CreateCardDefinition(CardType cardType, float weight)
    {
        // 创建内存中的卡牌定义。
        CardDefinition definition = ScriptableObject.CreateInstance<CardDefinition>();
        // 写入测试所需的牌型。
        typeof(CardDefinition).GetField("cardType", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(definition, cardType);
        // 写入测试所需的权重。
        SetCardWeight(definition, weight);
        // 返回已配置资产。
        return definition;
    }

    // 设置临时卡牌资产的发牌权重。
    private static void SetCardWeight(CardDefinition definition, float weight)
    {
        // 查找私有权重字段。
        FieldInfo weightField = typeof(CardDefinition).GetField("weight", BindingFlags.Instance | BindingFlags.NonPublic);
        // 断言权重字段存在。
        Assert.That(weightField, Is.Not.Null);
        // 写入测试权重。
        weightField.SetValue(definition, weight);
    }

    // 清理所有临时卡牌资产。
    private static void DestroyCardDefinitions(params CardDefinition[] definitions)
    {
        // 逐一销毁测试创建的临时资产。
        foreach (CardDefinition definition in definitions)
        {
            // 立即释放内存资产。
            UnityEngine.Object.DestroyImmediate(definition);
        }
    }
}
