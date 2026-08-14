/*
 * 保存单局内会在死亡时清空的手牌、印记、临时属性和材料状态。
 */
using System;
using System.Collections.Generic;

namespace LastPosition.Domain.Run
{
    public sealed class RunState
    {
        private readonly List<string> handCardIds = new List<string>();
        private readonly List<string> imprintIds = new List<string>();

        public RunState(string firstRoomId)
        {
            if (string.IsNullOrWhiteSpace(firstRoomId))
            {
                throw new ArgumentException("初始房间标识不能为空。", nameof(firstRoomId));
            }

            CurrentRoomId = firstRoomId;
        }

        public string CurrentRoomId { get; private set; }
        public IReadOnlyList<string> HandCardIds => handCardIds;
        public IReadOnlyList<string> ImprintIds => imprintIds;
        public int PendingDrawCount { get; private set; }
        public int TemporaryShield { get; private set; }
        public float TemporaryAttackBonus { get; private set; }
        public int MetaMaterialCount { get; private set; }

        public void MoveToRoom(string roomId)
        {
            if (string.IsNullOrWhiteSpace(roomId))
            {
                throw new ArgumentException("房间标识不能为空。", nameof(roomId));
            }

            CurrentRoomId = roomId;
        }

        public void AddHandCard(string cardId)
        {
            handCardIds.Add(RequireId(cardId, nameof(cardId)));
        }

        public void AddImprint(string imprintId)
        {
            imprintId = RequireId(imprintId, nameof(imprintId));
            if (!imprintIds.Contains(imprintId))
            {
                imprintIds.Add(imprintId);
            }
        }

        public void QueueDraw(int count)
        {
            if (count < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(count));
            }

            PendingDrawCount += count;
        }

        public void SetTemporaryShield(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            TemporaryShield = amount;
        }

        public void SetTemporaryAttackBonus(float bonus)
        {
            if (float.IsNaN(bonus) || float.IsInfinity(bonus))
            {
                throw new ArgumentOutOfRangeException(nameof(bonus));
            }

            TemporaryAttackBonus = bonus;
        }

        public void AddMetaMaterial(int amount)
        {
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            MetaMaterialCount += amount;
        }

        private static string RequireId(string value, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("标识不能为空。", parameterName);
            }

            return value;
        }
    }
}
