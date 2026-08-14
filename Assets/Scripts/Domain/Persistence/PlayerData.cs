/*
 * 保存跨局保留的玩家数据，并保持为不依赖 Unity 的纯数据对象。
 */
namespace LastPosition.Domain.Persistence
{
    public sealed class PlayerData
    {
        public int saveVersion = PlayerDataMigrator.CurrentVersion;
        public int metaMaterialCount;

        public int SaveVersion
        {
            get => saveVersion;
            set => saveVersion = value;
        }

        public int MetaMaterialCount
        {
            get => metaMaterialCount;
            set => metaMaterialCount = value;
        }
    }
}
