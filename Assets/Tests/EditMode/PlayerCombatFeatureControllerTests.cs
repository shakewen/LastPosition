/*
 * 验证玩家用牌 Feature 由 Application 层唯一拥有，并与 Unity Runtime 解耦。
 */
using System;
using System.Reflection;
using LastPosition.Application.Cards;
using LastPosition.Application.Combat;
using LastPosition.Domain.Cards;
using NUnit.Framework;

public sealed class PlayerCombatFeatureControllerTests
{
    [Test]
    public void ApplicationCombatFeature_ExposesAnExplicitActionPortAndController()
    {
        Type actionPortType = Type.GetType("LastPosition.Application.Combat.IPlayerCardActionPort, LastPosition.Application");
        Type controllerType = Type.GetType("LastPosition.Application.Combat.PlayerCombatFeatureController, LastPosition.Application");

        Assert.That(actionPortType, Is.Not.Null);
        Assert.That(controllerType, Is.Not.Null);
    }

    [Test]
    public void Constructor_DependsOnAnApplicationHandPortInsteadOfConcreteHandFeature()
    {
        Type handPortType = Type.GetType("LastPosition.Application.Cards.IHandCardPort, LastPosition.Application");
        Type controllerType = Type.GetType("LastPosition.Application.Combat.PlayerCombatFeatureController, LastPosition.Application");

        Assert.That(handPortType, Is.Not.Null);
        Assert.That(controllerType.GetConstructor(new[]
        {
            handPortType,
            typeof(IPlayerCardActionPort)
        }), Is.Not.Null);
    }

    [Test]
    public void Execute_WhenRuntimeActionSucceeds_ConsumesTheRequestedCard()
    {
        var hand = CreateHand("attack");
        var controller = new PlayerCombatFeatureController(hand, new RecordingActionPort(true));
        MethodInfo execute = typeof(PlayerCombatFeatureController).GetMethod("Execute");

        Assert.That(execute, Is.Not.Null);

        var request = new CardUseRequest("attack", 1f, 0f);
        var result = (CardUseResult)execute.Invoke(controller, new object[] { request });

        Assert.That(result.IsAccepted, Is.True);
        Assert.That(hand.Snapshot.Count, Is.EqualTo(0));
    }

    [Test]
    public void Execute_WhenRuntimeActionRejects_KeepsTheRequestedCard()
    {
        var hand = CreateHand("dodge");
        var controller = new PlayerCombatFeatureController(hand, new RecordingActionPort(false));
        MethodInfo execute = typeof(PlayerCombatFeatureController).GetMethod("Execute");

        Assert.That(execute, Is.Not.Null);

        var request = new CardUseRequest("dodge", 0f, 1f);
        var result = (CardUseResult)execute.Invoke(controller, new object[] { request });

        Assert.That(result.IsAccepted, Is.False);
        CollectionAssert.AreEqual(new[] { "dodge" }, hand.Snapshot.CardIds);
    }

    private static HandFeatureController CreateHand(string cardId)
    {
        var hand = new HandFeatureController(
            new HandConfiguration(0, 3, 1f, new[] { new HandDrawOption(cardId, 1f) }),
            new Random(7));
        hand.Restore(new[] { cardId });
        return hand;
    }

    private sealed class RecordingActionPort : IPlayerCardActionPort
    {
        private readonly bool accepted;

        public RecordingActionPort(bool accepted)
        {
            this.accepted = accepted;
        }

        public bool TryExecute(CardUseRequest request)
        {
            return accepted;
        }
    }
}
