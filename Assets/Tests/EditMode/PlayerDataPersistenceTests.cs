/*
 * 验证本地玩家数据的版本迁移和安全读写规则。
 */
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed class PlayerDataPersistenceTests
{
    [Test]
    public void Migrate_LegacyDataPreservesMetaMaterialAndUpdatesVersion()
    {
        Type playerDataType = GetDomainType("Persistence.PlayerData");
        Type migratorType = GetDomainType("Persistence.PlayerDataMigrator");

        Assert.That(playerDataType, Is.Not.Null);
        Assert.That(migratorType, Is.Not.Null);

        object legacyData = Activator.CreateInstance(playerDataType);
        SetProperty(legacyData, "SaveVersion", 0);
        SetProperty(legacyData, "MetaMaterialCount", 11);
        object migratedData = InvokeStatic(migratorType, "Migrate", legacyData);

        Assert.That(ReadProperty(migratedData, "SaveVersion"), Is.EqualTo(1));
        Assert.That(ReadProperty(migratedData, "MetaMaterialCount"), Is.EqualTo(11));
    }

    [Test]
    public void Migrate_UnknownFutureVersionReturnsSafeDefault()
    {
        Type playerDataType = GetDomainType("Persistence.PlayerData");
        Type migratorType = GetDomainType("Persistence.PlayerDataMigrator");

        Assert.That(playerDataType, Is.Not.Null);
        Assert.That(migratorType, Is.Not.Null);

        object futureData = Activator.CreateInstance(playerDataType);
        SetProperty(futureData, "SaveVersion", 99);
        SetProperty(futureData, "MetaMaterialCount", 11);
        object migratedData = InvokeStatic(migratorType, "Migrate", futureData);

        Assert.That(ReadProperty(migratedData, "SaveVersion"), Is.EqualTo(1));
        Assert.That(ReadProperty(migratedData, "MetaMaterialCount"), Is.EqualTo(0));
    }

    [Test]
    public void SaveAndLoad_CurrentVersionRetainsMetaMaterial()
    {
        const string saveKey = "LastPosition.Tests.PlayerDataPersistence";
        Type playerDataType = GetDomainType("Persistence.PlayerData");
        Type repositoryType = Type.GetType("LastPosition.Runtime.Persistence.PlayerDataRepository, LastPosition.Runtime");

        Assert.That(playerDataType, Is.Not.Null);
        Assert.That(repositoryType, Is.Not.Null);

        PlayerPrefs.DeleteKey(saveKey);
        try
        {
            object playerData = Activator.CreateInstance(playerDataType);
            SetProperty(playerData, "SaveVersion", 1);
            SetProperty(playerData, "MetaMaterialCount", 23);
            InvokeStatic(repositoryType, "Save", saveKey, playerData);
            object loadedData = InvokeStatic(repositoryType, "Load", saveKey);

            Assert.That(ReadProperty(loadedData, "SaveVersion"), Is.EqualTo(1));
            Assert.That(ReadProperty(loadedData, "MetaMaterialCount"), Is.EqualTo(23));
        }
        finally
        {
            PlayerPrefs.DeleteKey(saveKey);
            PlayerPrefs.Save();
        }
    }

    private static Type GetDomainType(string typeName)
    {
        return Type.GetType($"LastPosition.Domain.{typeName}, LastPosition.Domain");
    }

    private static object ReadProperty(object target, string propertyName)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        return property.GetValue(target);
    }

    private static void SetProperty(object target, string propertyName, object value)
    {
        PropertyInfo property = target.GetType().GetProperty(propertyName);
        Assert.That(property, Is.Not.Null, $"缺少属性 {propertyName}");
        property.SetValue(target, value);
    }

    private static object InvokeStatic(Type type, string methodName, params object[] arguments)
    {
        MethodInfo method = type.GetMethod(methodName, BindingFlags.Public | BindingFlags.Static);
        Assert.That(method, Is.Not.Null, $"缺少静态方法 {methodName}");
        return method.Invoke(null, arguments);
    }
}
