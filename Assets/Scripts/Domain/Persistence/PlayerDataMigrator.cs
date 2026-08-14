/*
 * 将历史存档升级到当前版本，并拒绝未知未来版本的数据。
 */
namespace LastPosition.Domain.Persistence
{
    public static class PlayerDataMigrator
    {
        public const int CurrentVersion = 1;

        public static PlayerData Migrate(PlayerData data)
        {
            if (data == null || data.SaveVersion > CurrentVersion)
            {
                return new PlayerData();
            }

            if (data.SaveVersion < CurrentVersion)
            {
                data.SaveVersion = CurrentVersion;
            }

            return data;
        }
    }
}
