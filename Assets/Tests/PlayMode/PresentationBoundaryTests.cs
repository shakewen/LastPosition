/*
 * 验证灰盒 HUD 被隔离在 Development，并为正式印记界面保留无 Unity 依赖的展示契约。
 */
using System;
using System.Reflection;
using LastPosition.Domain.Imprints;
using NUnit.Framework;
using UnityEngine;

public sealed class PresentationBoundaryTests
{
    [TestCase("TestRoomHandHUD")]
    [TestCase("TestRoomDebugHUD")]
    [TestCase("ImprintChoiceHUD")]
    [TestCase("ImprintChoiceHUDView")]
    [TestCase("ImprintInteractionPromptView")]
    public void DevelopmentOnlyHud_IsNotCompiledIntoRuntime(string typeName)
    {
        Assert.That(Type.GetType($"{typeName}, LastPosition.Runtime"), Is.Null);
        Assert.That(Type.GetType($"{typeName}, LastPosition.Development"), Is.Not.Null);
    }

    [Test]
    public void PlayerImprintInteractor_AwakeDoesNotCreatePromptComponent()
    {
        GameObject player = new GameObject("PresentationBoundaryTest_Player");
        try
        {
            player.AddComponent<PlayerImprintCollection>();
            player.AddComponent<PlayerImprintInteractor>();
            Type promptType = Type.GetType("ImprintInteractionPromptView, LastPosition.Runtime")
                ?? Type.GetType("ImprintInteractionPromptView, LastPosition.Development");

            Assert.That(promptType, Is.Not.Null);
            Assert.That(player.GetComponent(promptType), Is.Null);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(player);
        }
    }

    [Test]
    public void ImprintChoiceSnapshot_ConvertsTheCurrentDomainSessionToStableOptionIds()
    {
        CardImprintDefinition definition = new CardImprintDefinition(
            "fan-sector",
            "attack",
            ImprintRewardSource.CombatReward,
            1f,
            Array.Empty<CardTag>(),
            Array.Empty<CardTag>(),
            Array.Empty<CardTag>(),
            null,
            Array.Empty<ImprintParameter>());
        ImprintChoiceSession session = new ImprintChoiceSession(new ImprintCollection(), new[] { definition });
        Type snapshotType = Type.GetType("LastPosition.Application.Imprints.ImprintChoiceSnapshot, LastPosition.Application");

        Assert.That(snapshotType, Is.Not.Null);
        MethodInfo create = snapshotType.GetMethod("Create", BindingFlags.Static | BindingFlags.Public);
        Assert.That(create, Is.Not.Null);

        object snapshot = create.Invoke(null, new object[] { session, 0 });
        PropertyInfo options = snapshotType.GetProperty("Options");
        PropertyInfo selectedIndex = snapshotType.GetProperty("SelectedOptionIndex");
        Assert.That(options, Is.Not.Null);
        Assert.That(selectedIndex, Is.Not.Null);
        Assert.That(((System.Collections.ICollection)options.GetValue(snapshot)).Count, Is.EqualTo(1));
        Assert.That(selectedIndex.GetValue(snapshot), Is.EqualTo(0));
    }

    [Test]
    public void ImprintChoicePresentation_ExposesViewAndPresenterContracts()
    {
        Assert.That(Type.GetType("LastPosition.Presentation.Imprints.IImprintChoiceView, LastPosition.Presentation"), Is.Not.Null);
        Assert.That(Type.GetType("LastPosition.Presentation.Imprints.ImprintChoicePresenter, LastPosition.Presentation"), Is.Not.Null);
    }
}
