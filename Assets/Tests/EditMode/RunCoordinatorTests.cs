/*
 * 验证局内房间计划推进与死亡重置的纯领域规则。
 */
using System;
using System.Reflection;
using NUnit.Framework;

public sealed class RunCoordinatorTests
{
    [Test]
    public void CompleteCurrentRoom_AdvancesThroughConfiguredPlan()
    {
        Type roomPlanType = GetDomainType("Run.RoomPlan");
        Type coordinatorType = GetDomainType("Run.RunCoordinator");

        Assert.That(roomPlanType, Is.Not.Null);
        Assert.That(coordinatorType, Is.Not.Null);

        object roomPlan = Activator.CreateInstance(roomPlanType, new object[] { new[] { "node-0", "node-1", "node-2" } });
        object coordinator = Activator.CreateInstance(coordinatorType, new[] { roomPlan });

        Assert.That(ReadCurrentRoomId(coordinator), Is.EqualTo("node-0"));
        Assert.That(CompleteCurrentRoom(coordinator), Is.True);
        Assert.That(ReadCurrentRoomId(coordinator), Is.EqualTo("node-1"));
        Assert.That(CompleteCurrentRoom(coordinator), Is.True);
        Assert.That(ReadCurrentRoomId(coordinator), Is.EqualTo("node-2"));
        Assert.That(CompleteCurrentRoom(coordinator), Is.False);
        Assert.That(ReadCurrentRoomId(coordinator), Is.EqualTo("node-2"));
    }

    [Test]
    public void HandlePlayerDeath_ClearsRunStateAndPreservesMetaMaterial()
    {
        Type roomPlanType = GetDomainType("Run.RoomPlan");
        Type coordinatorType = GetDomainType("Run.RunCoordinator");
        Type playerDataType = GetDomainType("Persistence.PlayerData");

        Assert.That(roomPlanType, Is.Not.Null);
        Assert.That(coordinatorType, Is.Not.Null);
        Assert.That(playerDataType, Is.Not.Null);

        object roomPlan = Activator.CreateInstance(roomPlanType, new object[] { new[] { "node-0", "node-1" } });
        object coordinator = Activator.CreateInstance(coordinatorType, new[] { roomPlan });
        object runState = ReadProperty(coordinator, "CurrentRun");
        object playerData = Activator.CreateInstance(playerDataType);

        Invoke(runState, "AddHandCard", "attack-card");
        Invoke(runState, "AddImprint", "aoe-fan-sector");
        Invoke(runState, "QueueDraw", 2);
        Invoke(runState, "SetTemporaryShield", 3);
        Invoke(runState, "SetTemporaryAttackBonus", 25f);
        Invoke(runState, "AddMetaMaterial", 7);
        Invoke(coordinator, "HandlePlayerDeath", playerData);

        object resetRun = ReadProperty(coordinator, "CurrentRun");
        Assert.That(resetRun, Is.Not.SameAs(runState));
        Assert.That(ReadProperty(resetRun, "CurrentRoomId"), Is.EqualTo("node-0"));
        Assert.That(ReadCollectionCount(resetRun, "HandCardIds"), Is.EqualTo(0));
        Assert.That(ReadCollectionCount(resetRun, "ImprintIds"), Is.EqualTo(0));
        Assert.That(ReadProperty(resetRun, "PendingDrawCount"), Is.EqualTo(0));
        Assert.That(ReadProperty(resetRun, "TemporaryShield"), Is.EqualTo(0));
        Assert.That(ReadProperty(resetRun, "TemporaryAttackBonus"), Is.EqualTo(0f));
        Assert.That(ReadProperty(resetRun, "MetaMaterialCount"), Is.EqualTo(0));
        Assert.That(ReadProperty(playerData, "MetaMaterialCount"), Is.EqualTo(7));
    }

    private static Type GetDomainType(string typeName)
    {
        return Type.GetType($"LastPosition.Domain.{typeName}, LastPosition.Domain");
    }

    private static string ReadCurrentRoomId(object coordinator)
    {
        object runState = ReadProperty(coordinator, "CurrentRun");
        return (string)ReadProperty(runState, "CurrentRoomId");
    }

    private static bool CompleteCurrentRoom(object coordinator)
    {
        return (bool)Invoke(coordinator, "CompleteCurrentRoom");
    }

    private static int ReadCollectionCount(object target, string propertyName)
    {
        object collection = ReadProperty(target, propertyName);
        return (int)collection.GetType().GetProperty("Count").GetValue(collection);
    }

    private static object ReadProperty(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return property.GetValue(target);
    }

    private static object Invoke(object target, string methodName, params object[] arguments)
    {
        MethodInfo method = target.GetType().GetMethod(methodName);
        Assert.That(method, Is.Not.Null, $"缺少方法 {methodName}");
        return method.Invoke(target, arguments);
    }
}
