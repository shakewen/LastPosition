/*
 * 验证首批印记资产的固定数据契约与可配置数值完整性。
 */
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public sealed class CardImprintCatalogAssetTests
{
    private const string AssetFolder = "Assets/Data/Imprints";

    [TestCase("AttackFanSector", "attack", "AOE_FanSector", "", "CombatReward", "angle=45", "penetration=99")]
    [TestCase("AttackBurningRage", "attack", "Chargeable", "", "CombatReward", "chargeMinDuration=0.2", "chargeMaxDuration=1.2", "chargedDamageMultiplier=1.5", "chargeMoveSpeedMultiplier=0.8")]
    [TestCase("AttackOverbearing", "attack", "MultiShot", "", "CombatReward", "shotCount=3", "damagePerShotMultiplier=0.7")]
    [TestCase("AttackVampire", "attack", "OnKillHeal", "", "CombatReward", "healRatio=0.05")]
    [TestCase("DodgeHeartbreakTrail", "dodge", "LeaveTrailZone", "", "CombatReward", "trailRadius=0.5", "trailTickInterval=0.5", "trailDuration=2.5", "trailDamagePerTick=5")]
    [TestCase("DodgeDeflectionField", "dodge", "GrantShieldOnDash", "", "CombatReward", "shieldStacks=1", "shieldDuration=2")]
    [TestCase("DodgeWindingLeap", "dodge", "TeleportBehindEnemy,DodgeMovementForm", "DodgeMovementForm", "CombatReward", "behindOffset=1.5", "searchRadius=8", "iFrameDuration=0.3")]
    [TestCase("DodgeAceDriver", "dodge", "SlideMode,DodgeMovementForm,AllowActionDuringDash", "DodgeMovementForm", "CombatReward", "slideSpeedMultiplier=1.5", "slideDuration=0.4", "iFrameRatio=0.5", "turnControlRatio=0.2")]
    [TestCase("HealBloodOath", "heal", "NextAttackBuff", "", "CombatReward", "nextAttackDamageMultiplier=1.5")]
    [TestCase("HealBrutalStrike", "heal", "TempAttackBuffZone", "", "CombatReward", "tempAttackBuffDuration=3", "tempAttackDamageMultiplier=1.2")]
    [TestCase("HealElixir", "heal", "IncreaseMaxHP", "", "CombatReward", "maxHealthBonus=10")]
    public void CatalogAssets_MatchTheInitialElevenImprintDefinitions(
        string fileName,
        string cardId,
        string grantedTags,
        string exclusionGroup,
        string rewardSource,
        params string[] expectedParameters)
    {
        CardImprintDefinitionAsset asset = AssetDatabase.LoadAssetAtPath<CardImprintDefinitionAsset>($"{AssetFolder}/{fileName}.asset");

        Assert.That(asset, Is.Not.Null, $"缺少印记资产：{fileName}");
        MethodInfo createDefinition = asset.GetType().GetMethod("CreateDefinition");
        Assert.That(createDefinition, Is.Not.Null, "缺少 CreateDefinition");
        object definition = createDefinition.Invoke(asset, null);

        Assert.That(ReadProperty<string>(definition, "ImprintId"), Is.EqualTo(fileName));
        Assert.That(ReadProperty<string>(definition, "CardId"), Is.EqualTo(cardId));
        Assert.That(ReadProperty<object>(definition, "RewardSource").ToString(), Is.EqualTo(rewardSource));
        Assert.That(ReadProperty<float>(definition, "Weight"), Is.GreaterThan(0f));
        string actualExclusionGroup = ReadProperty<string>(definition, "ExclusionGroup");
        if (string.IsNullOrEmpty(exclusionGroup))
        {
            Assert.That(actualExclusionGroup, Is.Null.Or.Empty);
        }
        else
        {
            Assert.That(actualExclusionGroup, Is.EqualTo(exclusionGroup));
        }
        CollectionAssert.AreEquivalent(Split(grantedTags), ReadTags(ReadProperty<object>(definition, "GrantedTags")));
        CollectionAssert.AreEquivalent(expectedParameters, ReadParameters(ReadProperty<object>(definition, "Parameters")));
    }

    private static string[] Split(string values)
    {
        return string.IsNullOrEmpty(values) ? Array.Empty<string>() : values.Split(',');
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return (T)property.GetValue(target);
    }

    private static List<string> ReadTags(object values)
    {
        var result = new List<string>();
        foreach (object value in (System.Collections.IEnumerable)values)
        {
            result.Add(ReadProperty<string>(value, "Value"));
        }

        return result;
    }

    private static List<string> ReadParameters(object values)
    {
        var result = new List<string>();
        foreach (object value in (System.Collections.IEnumerable)values)
        {
            result.Add($"{ReadProperty<string>(value, "Key")}={ReadProperty<float>(value, "Value")}");
        }

        return result;
    }
}
