/*
 * 验证本局印记持有状态拒绝重复和互斥定义，并保留兼容标签。
 */
using NUnit.Framework;

public sealed class ImprintCollectionTests
{
    [Test]
    public void TryAdd_RejectsDuplicateAndSharedExclusionGroup()
    {
        object collection = ImprintTestFactory.CreateCollection();
        object teleport = ImprintTestFactory.CreateDefinition(
            "teleport", "dodge", "CombatReward", 1f, "DodgeMovementForm",
            new[] { "TeleportBehindEnemy", "DodgeMovementForm" });
        object slide = ImprintTestFactory.CreateDefinition(
            "slide", "dodge", "CombatReward", 1f, "DodgeMovementForm", new[] { "SlideMode" });

        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", teleport), Is.True);
        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", teleport), Is.False);
        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", slide), Is.False);
        Assert.That(ImprintTestFactory.CallBool(collection, "HasTag", ImprintTestFactory.CreateTag("DodgeMovementForm")), Is.True);
        Assert.That(ImprintTestFactory.CallBool(collection, "ContainsExclusionGroup", "DodgeMovementForm"), Is.True);
    }

    [Test]
    public void TryAdd_RequiresExistingTagsAndRejectsBlockingTags()
    {
        object collection = ImprintTestFactory.CreateCollection();
        object requiresTag = ImprintTestFactory.CreateDefinition(
            "requires", "attack", "CombatReward", 1f, null, null, new[] { "Required" });
        object provider = ImprintTestFactory.CreateDefinition(
            "provider", "attack", "CombatReward", 1f, null, new[] { "Required" });
        object blocker = ImprintTestFactory.CreateDefinition(
            "blocker", "attack", "CombatReward", 1f, null, new[] { "Blocked" });
        object blocked = ImprintTestFactory.CreateDefinition(
            "blocked", "attack", "CombatReward", 1f, null, null, null, new[] { "Blocked" });

        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", requiresTag), Is.False);
        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", provider), Is.True);
        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", requiresTag), Is.True);
        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", blocker), Is.True);
        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", blocked), Is.False);
    }

    [Test]
    public void TryAdd_StacksCompatibleTags()
    {
        object collection = ImprintTestFactory.CreateCollection();
        object fan = ImprintTestFactory.CreateDefinition("fan", "attack", "CombatReward", 1f, null, new[] { "AOE_FanSector" });
        object multi = ImprintTestFactory.CreateDefinition("multi", "attack", "CombatReward", 1f, null, new[] { "MultiShot" });

        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", fan), Is.True);
        Assert.That(ImprintTestFactory.CallBool(collection, "TryAdd", multi), Is.True);
        Assert.That(ImprintTestFactory.CallBool(collection, "HasTag", ImprintTestFactory.CreateTag("AOE_FanSector")), Is.True);
        Assert.That(ImprintTestFactory.CallBool(collection, "HasTag", ImprintTestFactory.CreateTag("MultiShot")), Is.True);
    }
}
