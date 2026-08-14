/*
 * 验证纯领域手牌状态的抽牌、补牌与消耗规则。
 */
using System;
using LastPosition.Domain.Cards;
using NUnit.Framework;

public sealed class HandStateTests
{
    [Test]
    public void Tick_WhenIntervalElapses_AddsConfiguredWeightedCard()
    {
        var configuration = new HandConfiguration(
            1,
            3,
            0.5f,
            new[] { new HandDrawOption("attack", 1f) });
        var hand = new HandState(configuration, new Random(7));

        hand.Reset();
        hand.Tick(0.5f);

        CollectionAssert.AreEqual(new[] { "attack", "attack" }, hand.CardIds);
    }

    [Test]
    public void TryUse_WhenCardExists_RemovesOnlyTheFirstMatchingCard()
    {
        var configuration = new HandConfiguration(
            2,
            3,
            1f,
            new[] { new HandDrawOption("attack", 1f) });
        var hand = new HandState(configuration, new Random(8));

        hand.Reset();
        bool wasUsed = hand.TryUse("attack");

        Assert.That(wasUsed, Is.True);
        Assert.That(hand.Count, Is.EqualTo(1));
    }
}
