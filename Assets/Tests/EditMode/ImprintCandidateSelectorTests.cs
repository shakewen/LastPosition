/*
 * 验证印记候选筛选和加权抽取只返回当前局可获得的定义。
 */
using System;
using System.Collections.Generic;
using NUnit.Framework;

public sealed class ImprintCandidateSelectorTests
{
    [Test]
    public void SelectCandidates_ExcludesIncompatibleDefinitions()
    {
        object collection = ImprintTestFactory.CreateCollection();
        object teleport = ImprintTestFactory.CreateDefinition(
            "teleport", "dodge", "CombatReward", 1f, "DodgeMovementForm",
            new[] { "TeleportBehindEnemy", "DodgeMovementForm" });
        object blocker = ImprintTestFactory.CreateDefinition(
            "blocker", "attack", "CombatReward", 1f, null, new[] { "Blocker" });
        object slide = ImprintTestFactory.CreateDefinition(
            "slide", "dodge", "CombatReward", 1f, "DodgeMovementForm", new[] { "SlideMode" });
        object valid = ImprintTestFactory.CreateDefinition(
            "multi-shot", "attack", "CombatReward", 1f, null, new[] { "MultiShot" });
        object wrongSource = ImprintTestFactory.CreateDefinition(
            "search-only", "heal", "SearchPickup", 1f, null, new[] { "NextAttackBuff" });
        object zeroWeight = ImprintTestFactory.CreateDefinition(
            "zero", "attack", "CombatReward", 0f, null, new[] { "AOE_FanSector" });
        object missingTag = ImprintTestFactory.CreateDefinition(
            "needs-tag", "attack", "CombatReward", 1f, null, null, new[] { "Required" });
        object blockedTag = ImprintTestFactory.CreateDefinition(
            "blocked-tag", "attack", "CombatReward", 1f, null, null, null, new[] { "Blocker" });

        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", teleport), Is.True);
        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", blocker), Is.True);

        object selector = ImprintTestFactory.CreateSelector();
        object candidates = ImprintTestFactory.Call(
            selector,
            "SelectCandidates",
            ImprintTestFactory.CreateRewardSource("CombatReward"),
            ImprintTestFactory.CreateDefinitions(teleport, slide, valid, wrongSource, zeroWeight, missingTag, blockedTag),
            collection);

        CollectionAssert.AreEquivalent(new[] { "multi-shot" }, ImprintTestFactory.ReadImprintIds(candidates));
    }

    [Test]
    public void Draw_ReturnsEligibleDefinitionsAtMostOnce()
    {
        object collection = ImprintTestFactory.CreateCollection();
        object zeroWeight = ImprintTestFactory.CreateDefinition("zero", "attack", "CombatReward", 0f);
        object first = ImprintTestFactory.CreateDefinition("first", "attack", "CombatReward", 1f);
        object second = ImprintTestFactory.CreateDefinition("second", "dodge", "CombatReward", 1f);

        object selector = ImprintTestFactory.CreateSelector();
        object selected = ImprintTestFactory.Call(
            selector,
            "Draw",
            ImprintTestFactory.CreateRewardSource("CombatReward"),
            ImprintTestFactory.CreateDefinitions(zeroWeight, first, second),
            collection,
            5,
            new Random(7));
        List<string> ids = ImprintTestFactory.ReadImprintIds(selected);

        Assert.That(ids, Has.Count.EqualTo(2));
        Assert.That(ids, Does.Not.Contain("zero"));
        Assert.That(new HashSet<string>(ids), Has.Count.EqualTo(2));
    }

    [Test]
    public void Draw_ReturnsAtMostOneDefinitionFromEachExclusionGroup()
    {
        object collection = ImprintTestFactory.CreateCollection();
        object teleport = ImprintTestFactory.CreateDefinition(
            "teleport", "dodge", "CombatReward", 1f, "DodgeMovementForm");
        object slide = ImprintTestFactory.CreateDefinition(
            "slide", "dodge", "CombatReward", 1f, "DodgeMovementForm");
        object multiShot = ImprintTestFactory.CreateDefinition(
            "multi-shot", "attack", "CombatReward", 1f);

        object selector = ImprintTestFactory.CreateSelector();
        object selected = ImprintTestFactory.Call(
            selector,
            "Draw",
            ImprintTestFactory.CreateRewardSource("CombatReward"),
            ImprintTestFactory.CreateDefinitions(teleport, slide, multiShot),
            collection,
            3,
            new Random(7));
        List<string> ids = ImprintTestFactory.ReadImprintIds(selected);

        Assert.That(ids, Has.Count.EqualTo(2));
        Assert.That(ids.Contains("teleport") && ids.Contains("slide"), Is.False);
    }
}
