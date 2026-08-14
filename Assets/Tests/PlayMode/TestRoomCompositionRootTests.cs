/*
 * 验证 TestRoom 组合根只通过显式引用装配输入、房间与印记 Feature。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class TestRoomCompositionRootTests
{
    [Test]
    public void TryCompose_WithExplicitBindings_EnablesExternalInputAndDisablesLegacyInput()
    {
        Type rootType = Type.GetType("TestRoomCompositionRoot, LastPosition.Bootstrap");
        Assert.That(rootType, Is.Not.Null);

        GameObject playerObject = new GameObject("TestRoomCompositionTest_Player");
        GameObject cameraObject = new GameObject("TestRoomCompositionTest_Camera");
        GameObject roomObject = new GameObject("TestRoomCompositionTest_Room");
        GameObject rootObject = new GameObject("TestRoomCompositionTest_Root");
        try
        {
            PlayerCombat playerCombat = playerObject.AddComponent<PlayerCombat>();
            PlayerHealth playerHealth = playerObject.AddComponent<PlayerHealth>();
            PlayerImprintCollection imprintCollection = playerObject.AddComponent<PlayerImprintCollection>();
            PlayerImprintInteractor imprintInteractor = playerObject.AddComponent<PlayerImprintInteractor>();
            PlayerCombatInputAdapter inputAdapter = playerObject.AddComponent<PlayerCombatInputAdapter>();
            Camera aimCamera = cameraObject.AddComponent<Camera>();
            CombatRoomWaveController roomController = roomObject.AddComponent<CombatRoomWaveController>();
            Component root = rootObject.AddComponent(rootType);

            SetField(root, "playerCombat", playerCombat);
            SetField(root, "playerHealth", playerHealth);
            SetField(root, "playerInput", inputAdapter);
            SetField(root, "aimCamera", aimCamera);
            SetField(root, "imprintInteractor", imprintInteractor);
            SetField(root, "imprintCollection", imprintCollection);
            SetField(root, "combatRoom", roomController);

            Assert.That(CallBool(root, "TryCompose"), Is.True);
            Assert.That(ReadProperty<bool>(root, "IsComposed"), Is.True);
            Assert.That(playerHealth.IsConfigured, Is.True);
            Assert.That(ReadProperty<bool>(playerCombat, "UsesLegacyInput"), Is.False);
            Assert.That(ReadProperty<bool>(inputAdapter, "IsExternalInputEnabled"), Is.True);
            Assert.That(ReadProperty<PlayerCombat>(inputAdapter, "PlayerCombat"), Is.SameAs(playerCombat));
            Assert.That(ReadProperty<Camera>(inputAdapter, "AimCamera"), Is.SameAs(aimCamera));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(rootObject);
            UnityEngine.Object.DestroyImmediate(roomObject);
            UnityEngine.Object.DestroyImmediate(cameraObject);
            UnityEngine.Object.DestroyImmediate(playerObject);
        }
    }

    [Test]
    public void TryCompose_WhenAimCameraIsMissing_RejectsWithoutChangingInputMode()
    {
        Type rootType = Type.GetType("TestRoomCompositionRoot, LastPosition.Bootstrap");
        Assert.That(rootType, Is.Not.Null);

        GameObject playerObject = new GameObject("TestRoomCompositionTest_MissingCameraPlayer");
        GameObject roomObject = new GameObject("TestRoomCompositionTest_MissingCameraRoom");
        GameObject rootObject = new GameObject("TestRoomCompositionTest_MissingCameraRoot");
        try
        {
            PlayerCombat playerCombat = playerObject.AddComponent<PlayerCombat>();
            PlayerHealth playerHealth = playerObject.AddComponent<PlayerHealth>();
            PlayerImprintCollection imprintCollection = playerObject.AddComponent<PlayerImprintCollection>();
            PlayerImprintInteractor imprintInteractor = playerObject.AddComponent<PlayerImprintInteractor>();
            PlayerCombatInputAdapter inputAdapter = playerObject.AddComponent<PlayerCombatInputAdapter>();
            CombatRoomWaveController roomController = roomObject.AddComponent<CombatRoomWaveController>();
            Component root = rootObject.AddComponent(rootType);

            SetField(root, "playerCombat", playerCombat);
            SetField(root, "playerHealth", playerHealth);
            SetField(root, "playerInput", inputAdapter);
            SetField(root, "imprintInteractor", imprintInteractor);
            SetField(root, "imprintCollection", imprintCollection);
            SetField(root, "combatRoom", roomController);

            LogAssert.Expect(LogType.Error, "TestRoomCompositionRoot 缺少 playerCombat、playerHealth、playerInput、aimCamera、imprintInteractor、imprintCollection 或 combatRoom 引用。");
            Assert.That(CallBool(root, "TryCompose"), Is.False);
            Assert.That(ReadProperty<bool>(root, "IsComposed"), Is.False);
            Assert.That(playerHealth.IsConfigured, Is.False);
            Assert.That(ReadProperty<bool>(playerCombat, "UsesLegacyInput"), Is.True);
            Assert.That(ReadProperty<bool>(inputAdapter, "IsExternalInputEnabled"), Is.False);
            Assert.That(ReadProperty<string>(root, "LastError"), Does.Contain("aimCamera"));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(rootObject);
            UnityEngine.Object.DestroyImmediate(roomObject);
            UnityEngine.Object.DestroyImmediate(playerObject);
        }
    }

    private static bool CallBool(object target, string methodName)
    {
        MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(method, Is.Not.Null, $"Missing method: {methodName}");
        return (bool)method.Invoke(target, null);
    }

    private static T ReadProperty<T>(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);
        Assert.That(property, Is.Not.Null, $"Missing property: {propertyName}");
        return (T)property.GetValue(target);
    }

    private static void SetField(object target, string fieldName, object value)
    {
        FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.That(field, Is.Not.Null, $"Missing field: {fieldName}");
        field.SetValue(target, value);
    }
}
