/*
 * 使用 Unity PlayerPrefs 持久化跨局玩家数据，并在读取时执行版本迁移。
 */
using System;
using LastPosition.Domain.Persistence;
using UnityEngine;

namespace LastPosition.Runtime.Persistence
{
    public static class PlayerDataRepository
    {
        public static void Save(string key, PlayerData data)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("存档键不能为空。", nameof(key));
            }

            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            PlayerData migratedData = PlayerDataMigrator.Migrate(data);
            PlayerPrefs.SetString(key, JsonUtility.ToJson(migratedData));
            PlayerPrefs.Save();
        }

        public static PlayerData Load(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("存档键不能为空。", nameof(key));
            }

            if (!PlayerPrefs.HasKey(key))
            {
                return new PlayerData();
            }

            string json = PlayerPrefs.GetString(key);
            PlayerData data = JsonUtility.FromJson<PlayerData>(json);
            return PlayerDataMigrator.Migrate(data);
        }
    }
}
