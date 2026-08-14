/*
 * 验证 Application 手牌控制器只通过快照和事实事件公开状态变化。
 */
using System;
using System.Reflection;
using LastPosition.Application.Cards;
using LastPosition.Domain.Cards;
using NUnit.Framework;

public sealed class HandFeatureControllerTests
{
    [Test]
    public void Tick_WhenCardIsDrawn_PublishesTheLatestSnapshot()
    {
        var configuration = new HandConfiguration(
            1,
            3,
            0.5f,
            new[] { new HandDrawOption("attack", 1f) });
        var controller = new HandFeatureController(configuration, new Random(9));
        HandSnapshot snapshot = null;
        controller.Changed += value => snapshot = value;

        controller.Reset();
        controller.Tick(0.5f);

        Assert.That(snapshot, Is.Not.Null);
        CollectionAssert.AreEqual(new[] { "attack", "attack" }, snapshot.CardIds);
    }

    [Test]
    public void Restore_WhenCardIdsAreConfigured_ReplacesTheHandAndPublishesSnapshot()
    {
        var configuration = new HandConfiguration(
            0,
            3,
            0.5f,
            new[]
            {
                new HandDrawOption("attack", 1f),
                new HandDrawOption("dodge", 1f)
            });
        var controller = new HandFeatureController(configuration, new Random(10));
        HandSnapshot snapshot = null;
        controller.Changed += value => snapshot = value;
        MethodInfo restore = typeof(HandFeatureController).GetMethod("Restore");

        Assert.That(restore, Is.Not.Null);
        restore.Invoke(controller, new object[] { new[] { "dodge", "attack" } });

        CollectionAssert.AreEqual(new[] { "dodge", "attack" }, controller.Snapshot.CardIds);
        CollectionAssert.AreEqual(new[] { "dodge", "attack" }, snapshot.CardIds);
    }
}
