/*
 * 验证战斗房清场奖励按当前合法候选生成一枚或同批两枚地面印记。
 */
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class CombatRoomImprintRewardSpawnerTests
{
    private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

    [TearDown]
    public void TearDown()
    {
        for (int index = createdObjects.Count - 1; index >= 0; index--)
        {
            if (createdObjects[index] != null)
            {
                UnityEngine.Object.DestroyImmediate(createdObjects[index]);
            }
        }

        createdObjects.Clear();
    }

    [Test]
    public void TrySpawnCombatReward_WithTwoEligibleCandidates_CreatesTwoPickupsForOneDrop()
    {
        Component spawner = CreateSpawner(CreateAsset("fan-sector"), CreateAsset("multi-shot"));

        Assert.That(CallInt(spawner, "TrySpawnCombatReward"), Is.EqualTo(2));

        ImprintPickup[] pickups = spawner.GetComponentsInChildren<ImprintPickup>(true);
        ImprintChoiceDrop[] drops = spawner.GetComponentsInChildren<ImprintChoiceDrop>(true);
        Assert.That(pickups, Has.Length.EqualTo(2));
        Assert.That(drops, Has.Length.EqualTo(1));
        Assert.That(GetField<ImprintChoiceDrop>(pickups[0], "choiceDrop"), Is.SameAs(drops[0]));
        Assert.That(GetField<ImprintChoiceDrop>(pickups[1], "choiceDrop"), Is.SameAs(drops[0]));
        Assert.That(GetField<CardImprintDefinitionAsset[]>(drops[0], "options"), Has.Length.EqualTo(2));
    }

    [Test]
    public void TrySpawnCombatReward_WithOneEligibleCandidate_CreatesOnePickup()
    {
        Component spawner = CreateSpawner(CreateAsset("fan-sector"));

        Assert.That(CallInt(spawner, "TrySpawnCombatReward"), Is.EqualTo(1));
        Assert.That(spawner.GetComponentsInChildren<ImprintPickup>(true), Has.Length.EqualTo(1));
        Assert.That(spawner.GetComponentsInChildren<ImprintChoiceDrop>(true)[0].GetComponent<ImprintChoiceDrop>(), Is.Not.Null);
    }

    [Test]
    public void TrySpawnCombatReward_WithNoEligibleCandidate_CreatesNothing()
    {
        Component spawner = CreateSpawner();

        Assert.That(CallInt(spawner, "TrySpawnCombatReward"), Is.Zero);
        Assert.That(spawner.GetComponentsInChildren<ImprintPickup>(true), Is.Empty);
        Assert.That(spawner.GetComponentsInChildren<ImprintChoiceDrop>(true), Is.Empty);
    }

    private Component CreateSpawner(params CardImprintDefinitionAsset[] definitions)
    {
        GameObject spawnerObject = CreateGameObject("CombatRoomImprintRewardSpawnerTest_Spawner");
        GameObject playerObject = CreateGameObject("CombatRoomImprintRewardSpawnerTest_Player");
        PlayerImprintCollection playerImprints = playerObject.AddComponent<PlayerImprintCollection>();
        GameObject pickupPrefabObject = CreateGameObject("CombatRoomImprintRewardSpawnerTest_PickupPrefab");
        ImprintPickup pickupPrefab = pickupPrefabObject.AddComponent<ImprintPickup>();
        Component spawner = spawnerObject.AddComponent(RequireType("CombatRoomImprintRewardSpawner", "LastPosition.Runtime"));

        SetField(spawner, "pickupPrefab", pickupPrefab);
        SetField(spawner, "definitionPool", definitions);
        SetField(spawner, "playerImprints", playerImprints);
        return spawner;
    }

    private CardImprintDefinitionAsset CreateAsset(string imprintId)
    {
        CardImprintDefinitionAsset asset = ScriptableObject.CreateInstance<CardImprintDefinitionAsset>();
        SetField(asset, "imprintId", imprintId);
        SetField(asset, "cardId", "attack");
        SetField(asset, "rewardSource", CreateRewardSource());
        SetField(asset, "weight", 1f);
        createdObjects.Add(asset);
        return asset;
    }

    private GameObject CreateGameObject(string name)
    {
        GameObject gameObject = new GameObject(name);
        createdObjects.Add(gameObject);
        return gameObject;
    }

    private static Type RequireType(string typeName, string assemblyName)
    {
        Type type = Type.GetType($"{typeName}, {assemblyName}");
        Assert.That(type, Is.Not.Null, $"缺少类型 {typeName}");
        return type;
    }

    private static object CreateRewardSource()
    {
        Type type = RequireType("LastPosition.Domain.Imprints.ImprintRewardSource", "LastPosition.Domain");
        return Enum.Parse(type, "CombatReward");
    }

    private static int CallInt(Component component, string methodName)
    {
        MethodInfo method = component.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        return (int)method.Invoke(component, null);
    }

    private static T GetField<T>(object target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"缺少字段 {fieldName}");
        return (T)field.GetValue(target);
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"缺少字段 {fieldName}");
        field.SetValue(target, value);
    }
}
