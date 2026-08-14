/*
 * 验证正式战斗房间的波次、阵型和槽位数据契约，避免依赖灰盒房间逻辑。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class RoomTemplateDefinitionTests
{
    [Test]
    public void DefaultTemplateId_IsThemeNeutral()
    {
        RoomTemplateDefinition definition = ScriptableObject.CreateInstance<RoomTemplateDefinition>();
        try
        {
            Assert.That(definition.TemplateId, Is.EqualTo("standard-combat-01"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(definition);
        }
    }

    [Test]
    public void RoomWaveDataContracts_ExposeRequiredRuntimeTypesAndMethods()
    {
        Type waveType = Type.GetType("CombatWaveDefinition, LastPosition.Runtime");
        Type formationType = Type.GetType("SpawnFormationDefinition, LastPosition.Runtime");
        Type slotType = Type.GetType("SpawnSlotDefinition, LastPosition.Runtime");
        Type weightedPrefabType = Type.GetType("WeightedEnemyPrefab, LastPosition.Runtime");

        Assert.That(waveType, Is.Not.Null);
        Assert.That(formationType, Is.Not.Null);
        Assert.That(slotType, Is.Not.Null);
        Assert.That(weightedPrefabType, Is.Not.Null);

        Assert.That(waveType.GetMethod("Validate"), Is.Not.Null);
        Assert.That(waveType.GetMethod("SelectFormation"), Is.Not.Null);
    }

    [Test]
    public void Validate_WaveMaximumExceedsSelectedFormationSlots_ReturnsFalse()
    {
        CombatWaveDefinition wave = CreateWave(minimum: 3, maximum: 4, slotCount: 3, firstWeight: 1f, secondWeight: 1f);

        bool isValid = wave.Validate(out string error);

        Assert.That(isValid, Is.False);
        Assert.That(error, Does.Contain("maxEnemyCount"));
    }

    [Test]
    public void SelectFormation_OnlyUsesConfiguredFormationAndPositiveWeight()
    {
        CombatWaveDefinition wave = CreateWave(minimum: 2, maximum: 2, slotCount: 2, firstWeight: 0f, secondWeight: 3f);

        SpawnFormationDefinition formation = wave.SelectFormation(new System.Random(7));

        Assert.That(formation, Is.Not.Null);
        Assert.That(GetField<string>(formation, "formationId"), Is.EqualTo("second"));
    }

    [Test]
    public void TryGetSpawnAnchor_WhenAnchorIdExists_ReturnsExactHandPlacedTransform()
    {
        Type roomType = Type.GetType("StandardCombatRoomTemplate, LastPosition.Runtime");
        Type anchorType = Type.GetType("SpawnAnchor, LastPosition.Runtime");
        Assert.That(roomType, Is.Not.Null);
        Assert.That(anchorType, Is.Not.Null);

        GameObject roomObject = new GameObject("Room");
        GameObject anchorObject = new GameObject("far-left");
        try
        {
            anchorObject.transform.SetParent(roomObject.transform);
            Component room = roomObject.AddComponent(roomType);
            Component anchorComponent = anchorObject.AddComponent(anchorType);
            SetField(anchorComponent, "anchorId", "far-left");

            Array anchors = Array.CreateInstance(anchorType, 1);
            anchors.SetValue(anchorComponent, 0);
            SetField(room, "spawnAnchors", anchors);

            MethodInfo tryGetSpawnAnchor = roomType.GetMethod("TryGetSpawnAnchor");
            Assert.That(tryGetSpawnAnchor, Is.Not.Null);
            object[] arguments = { "far-left", null };
            bool found = (bool)tryGetSpawnAnchor.Invoke(room, arguments);

            Assert.That(found, Is.True);
            Assert.That(arguments[1], Is.EqualTo(anchorObject.transform));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(roomObject);
        }
    }

    [Test]
    public void ExitGate_OpenAndClose_TogglesOnlyItsConfiguredBlockerAndVisual()
    {
        Type gateType = Type.GetType("CombatRoomExitGate, LastPosition.Runtime");
        Assert.That(gateType, Is.Not.Null);

        GameObject gateObject = new GameObject("ExitGate");
        GameObject openVisual = new GameObject("OpenVisual");
        try
        {
            BoxCollider2D blocker = gateObject.AddComponent<BoxCollider2D>();
            Component gate = gateObject.AddComponent(gateType);
            SetField(gate, "blocker", blocker);
            SetField(gate, "openVisual", openVisual);

            gateType.GetMethod("Close").Invoke(gate, null);
            Assert.That(blocker.enabled, Is.True);
            Assert.That(openVisual.activeSelf, Is.False);

            gateType.GetMethod("Open").Invoke(gate, null);
            Assert.That(blocker.enabled, Is.False);
            Assert.That(openVisual.activeSelf, Is.True);
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(openVisual);
            UnityEngine.Object.DestroyImmediate(gateObject);
        }
    }

    private static CombatWaveDefinition CreateWave(int minimum, int maximum, int slotCount, float firstWeight, float secondWeight)
    {
        CombatWaveDefinition wave = new CombatWaveDefinition();
        SetField(wave, "minimumEnemyCount", minimum);
        SetField(wave, "maximumEnemyCount", maximum);
        SetField(wave, "formations", new[]
        {
            CreateFormation("first", firstWeight, slotCount),
            CreateFormation("second", secondWeight, slotCount)
        });
        return wave;
    }

    private static SpawnFormationDefinition CreateFormation(string formationId, float weight, int slotCount)
    {
        SpawnFormationDefinition formation = new SpawnFormationDefinition();
        SpawnSlotDefinition[] slots = new SpawnSlotDefinition[slotCount];
        for (int index = 0; index < slotCount; index++)
        {
            slots[index] = new SpawnSlotDefinition();
        }

        SetField(formation, "formationId", formationId);
        SetField(formation, "weight", weight);
        SetField(formation, "slots", slots);
        return formation;
    }

    private static void SetField<T>(object target, string fieldName, T value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Missing serialized field: {fieldName}");
        field.SetValue(target, value);
    }

    private static T GetField<T>(object target, string fieldName)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Missing serialized field: {fieldName}");
        return (T)field.GetValue(target);
    }
}
