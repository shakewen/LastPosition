/*
 * 验证正式战斗房只从完整阵型刷怪，并在死亡反馈完成后推进或开放出口。
 */
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class CombatRoomWaveControllerTests
{
    private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();

    [Test]
    public void TrySpawn_PrefabWithoutEnemyRuntime_IsRejected()
    {
        GameObject roomObject = new GameObject("CombatRoomWaveTest_RuntimeOnlyRoom");
        GameObject anchorObject = new GameObject("CombatRoomWaveTest_RuntimeOnlyAnchor");
        anchorObject.transform.SetParent(roomObject.transform);
        SpawnAnchor anchor = anchorObject.AddComponent<SpawnAnchor>();
        SetField(anchor, "anchorId", "spawn-a");
        StandardCombatRoomTemplate room = roomObject.AddComponent<StandardCombatRoomTemplate>();
        SetField(room, "spawnAnchors", new[] { anchor });

        GameObject prefab = new GameObject("CombatRoomWaveTest_LegacyEnemyPrefab");
        prefab.AddComponent<EnemyHealth>();
        WeightedEnemyPrefab weightedPrefab = new WeightedEnemyPrefab();
        SetField(weightedPrefab, "prefab", prefab);
        SetField(weightedPrefab, "weight", 1f);
        SpawnSlotDefinition slot = new SpawnSlotDefinition();
        SetField(slot, "anchorId", "spawn-a");
        SetField(slot, "enemyPrefabs", new[] { weightedPrefab });

        bool spawned = CombatRoomWaveSpawner.TrySpawn(room, null, new System.Random(7), slot, out EnemyHealth health, out string error);

        Assert.That(spawned, Is.False);
        Assert.That(health, Is.Null);
        Assert.That(error, Does.Contain("EnemyRuntime"));
    }

    [TearDown]
    public void TearDown()
    {
        foreach (GameObject item in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
        {
            if (item != null && item.name.StartsWith("CombatRoomWaveTest", StringComparison.Ordinal))
            {
                UnityEngine.Object.DestroyImmediate(item);
            }
        }

        foreach (UnityEngine.Object asset in createdAssets)
        {
            if (asset != null)
            {
                UnityEngine.Object.DestroyImmediate(asset);
            }
        }

        createdAssets.Clear();
    }

    [Test]
    public void CurrentWaveHasLivingEnemy_DoesNotSpawnNextWave()
    {
        Type controllerType = GetControllerType();
        Component controller = CreateController(controllerType, waveCount: 2, deathEffectDuration: 0f);

        Invoke(controller, "BeginRun");
        Invoke(controller, "Tick", 0f);
        Invoke(controller, "Tick", 10f);

        Assert.That(GetProperty<int>(controller, "CurrentWaveIndex"), Is.EqualTo(0));
        Assert.That(GetProperty<int>(controller, "LivingEnemyCount"), Is.EqualTo(1));
    }

    [UnityTest]
    public IEnumerator FinalWaveCleared_OpensExitOnlyAfterDeathEffectCompletes()
    {
        Type controllerType = GetControllerType();
        Component controller = CreateController(controllerType, waveCount: 1, deathEffectDuration: 0.1f);

        Invoke(controller, "BeginRun");
        Invoke(controller, "Tick", 0f);
        EnemyHealth enemy = GetSingleLivingEnemy(controller);

        enemy.TryTakeDamage(enemy.MaxHealth);

        CombatRoomExitGate exitGate = GetProperty<CombatRoomExitGate>(controller, "ExitGate");
        Assert.That(exitGate.IsOpen, Is.False);

        yield return new WaitForSeconds(0.15f);

        Assert.That(exitGate.IsOpen, Is.True);
    }

    [UnityTest]
    public IEnumerator FinalWaveCleared_SpawnsOneCombatImprintReward()
    {
        Type controllerType = GetControllerType();
        Component controller = CreateController(controllerType, waveCount: 1, deathEffectDuration: 0f);
        Component rewardSpawner = AddRewardSpawner(controller.gameObject);
        SetField(controller, "rewardSpawner", rewardSpawner);

        Invoke(controller, "BeginRun");
        Invoke(controller, "Tick", 0f);
        EnemyHealth enemy = GetSingleLivingEnemy(controller);

        enemy.TryTakeDamage(enemy.MaxHealth);

        yield return null;
        yield return null;

        Assert.That(rewardSpawner.GetComponentsInChildren<ImprintPickup>(true), Has.Length.EqualTo(1));
    }

    private Component CreateController(Type controllerType, int waveCount, float deathEffectDuration)
    {
        GameObject roomObject = new GameObject("CombatRoomWaveTest_Room");
        GameObject gateObject = new GameObject("CombatRoomWaveTest_Gate");
        gateObject.transform.SetParent(roomObject.transform);
        BoxCollider2D blocker = gateObject.AddComponent<BoxCollider2D>();
        CombatRoomExitGate exitGate = gateObject.AddComponent<CombatRoomExitGate>();
        SetField(exitGate, "blocker", blocker);

        GameObject anchorObject = new GameObject("CombatRoomWaveTest_Anchor");
        anchorObject.transform.SetParent(roomObject.transform);
        SpawnAnchor anchor = anchorObject.AddComponent<SpawnAnchor>();
        SetField(anchor, "anchorId", "spawn-a");

        GameObject prefab = CreateEnemyPrefab(deathEffectDuration);
        RoomTemplateDefinition definition = CreateRoomDefinition(prefab, waveCount);
        StandardCombatRoomTemplate room = roomObject.AddComponent<StandardCombatRoomTemplate>();
        SetField(room, "definition", definition);
        SetField(room, "spawnAnchors", new[] { anchor });
        SetField(room, "exitGate", exitGate);

        Component controller = roomObject.AddComponent(controllerType);
        SetField(controller, "room", room);
        ((Behaviour)controller).enabled = false;
        return controller;
    }

    private GameObject CreateEnemyPrefab(float deathEffectDuration)
    {
        EnemyProfile profile = ScriptableObject.CreateInstance<EnemyProfile>();
        createdAssets.Add(profile);
        SetField(profile, "maxHealth", 5);

        GameObject prefab = new GameObject("CombatRoomWaveTest_EnemyPrefab");
        EnemyRuntime runtime = prefab.AddComponent<EnemyRuntime>();
        SetField(runtime, "profile", profile);
        EnemyLifecycleEffect effect = prefab.AddComponent<EnemyLifecycleEffect>();
        SetField(effect, "spawnEffectDuration", 0f);
        SetField(effect, "deathEffectDuration", deathEffectDuration);
        prefab.AddComponent<EnemyHealth>();
        return prefab;
    }

    private Component AddRewardSpawner(GameObject roomObject)
    {
        GameObject playerObject = new GameObject("CombatRoomWaveTest_ImprintPlayer");
        PlayerImprintCollection collection = playerObject.AddComponent<PlayerImprintCollection>();
        GameObject pickupPrefabObject = new GameObject("CombatRoomWaveTest_ImprintPickupPrefab");
        ImprintPickup pickupPrefab = pickupPrefabObject.AddComponent<ImprintPickup>();
        CardImprintDefinitionAsset definition = ScriptableObject.CreateInstance<CardImprintDefinitionAsset>();
        createdAssets.Add(definition);
        SetField(definition, "imprintId", "fan-sector");
        SetField(definition, "cardId", "attack");
        SetField(definition, "rewardSource", CreateRewardSource());
        SetField(definition, "weight", 1f);

        GameObject spawnerObject = new GameObject("CombatRoomWaveTest_RewardSpawner");
        spawnerObject.transform.SetParent(roomObject.transform);
        Component spawner = spawnerObject.AddComponent(RequireType("CombatRoomImprintRewardSpawner", "LastPosition.Runtime"));
        SetField(spawner, "pickupPrefab", pickupPrefab);
        SetField(spawner, "definitionPool", new[] { definition });
        SetField(spawner, "playerImprints", collection);
        return spawner;
    }

    private RoomTemplateDefinition CreateRoomDefinition(GameObject prefab, int waveCount)
    {
        RoomTemplateDefinition definition = ScriptableObject.CreateInstance<RoomTemplateDefinition>();
        createdAssets.Add(definition);
        CombatWaveDefinition[] waves = new CombatWaveDefinition[waveCount];
        for (int index = 0; index < waves.Length; index++)
        {
            WeightedEnemyPrefab weightedPrefab = new WeightedEnemyPrefab();
            SetField(weightedPrefab, "prefab", prefab);
            SetField(weightedPrefab, "weight", 1f);

            SpawnSlotDefinition slot = new SpawnSlotDefinition();
            SetField(slot, "anchorId", "spawn-a");
            SetField(slot, "enemyPrefabs", new[] { weightedPrefab });

            SpawnFormationDefinition formation = new SpawnFormationDefinition();
            SetField(formation, "weight", 1f);
            SetField(formation, "slots", new[] { slot });

            CombatWaveDefinition wave = new CombatWaveDefinition();
            SetField(wave, "minimumEnemyCount", 1);
            SetField(wave, "maximumEnemyCount", 1);
            SetField(wave, "activationDelay", 0f);
            SetField(wave, "formations", new[] { formation });
            waves[index] = wave;
        }

        SetField(definition, "waves", waves);
        return definition;
    }

    private static Type GetControllerType()
    {
        Type controllerType = Type.GetType("CombatRoomWaveController, LastPosition.Runtime");
        Assert.That(controllerType, Is.Not.Null);
        return controllerType;
    }

    private static Type RequireType(string typeName, string assemblyName)
    {
        Type type = Type.GetType($"{typeName}, {assemblyName}");
        Assert.That(type, Is.Not.Null, $"Missing type: {typeName}");
        return type;
    }

    private static object CreateRewardSource()
    {
        Type type = RequireType("LastPosition.Domain.Imprints.ImprintRewardSource", "LastPosition.Domain");
        return Enum.Parse(type, "CombatReward");
    }

    private static EnemyHealth GetSingleLivingEnemy(Component controller)
    {
        IEnumerable enemies = GetProperty<IEnumerable>(controller, "LivingEnemies");
        foreach (object item in enemies)
        {
            return item as EnemyHealth;
        }

        Assert.Fail("Expected one living enemy.");
        return null;
    }

    private static void Invoke(Component component, string methodName, params object[] arguments)
    {
        MethodInfo method = component.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"Missing method: {methodName}");
        method.Invoke(component, arguments);
    }

    private static T GetProperty<T>(Component component, string propertyName)
    {
        PropertyInfo property = component.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"Missing property: {propertyName}");
        return (T)property.GetValue(component);
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Missing serialized field: {fieldName}");
        field.SetValue(target, value);
    }
}
