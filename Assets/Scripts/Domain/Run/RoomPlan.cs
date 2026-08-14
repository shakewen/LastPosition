/*
 * 定义一局游戏的房间顺序，并提供当前房间的下一房间查询。
 */
using System;
using System.Collections.Generic;

namespace LastPosition.Domain.Run
{
    public sealed class RoomPlan
    {
        private readonly List<string> roomIds;

        public RoomPlan(params string[] roomIds)
        {
            if (roomIds == null || roomIds.Length == 0)
            {
                throw new ArgumentException("房间计划至少需要一个房间。", nameof(roomIds));
            }

            this.roomIds = new List<string>(roomIds.Length);
            foreach (string roomId in roomIds)
            {
                if (string.IsNullOrWhiteSpace(roomId))
                {
                    throw new ArgumentException("房间标识不能为空。", nameof(roomIds));
                }

                if (this.roomIds.Contains(roomId))
                {
                    throw new ArgumentException("房间计划不能包含重复房间标识。", nameof(roomIds));
                }

                this.roomIds.Add(roomId);
            }
        }

        public string FirstRoomId => roomIds[0];

        public bool TryGetNextRoomId(string currentRoomId, out string nextRoomId)
        {
            int currentIndex = roomIds.IndexOf(currentRoomId);
            if (currentIndex < 0 || currentIndex >= roomIds.Count - 1)
            {
                nextRoomId = null;
                return false;
            }

            nextRoomId = roomIds[currentIndex + 1];
            return true;
        }
    }
}
