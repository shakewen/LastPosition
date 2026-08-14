/*
 * 协调房间计划推进与玩家死亡后的单局状态重置。
 */
using System;
using LastPosition.Domain.Persistence;

namespace LastPosition.Domain.Run
{
    public sealed class RunCoordinator
    {
        private readonly RoomPlan roomPlan;

        public RunCoordinator(RoomPlan roomPlan)
        {
            this.roomPlan = roomPlan ?? throw new ArgumentNullException(nameof(roomPlan));
            CurrentRun = CreateNewRun();
        }

        public RunState CurrentRun { get; private set; }

        public bool CompleteCurrentRoom()
        {
            if (!roomPlan.TryGetNextRoomId(CurrentRun.CurrentRoomId, out string nextRoomId))
            {
                return false;
            }

            CurrentRun.MoveToRoom(nextRoomId);
            return true;
        }

        public void HandlePlayerDeath(PlayerData playerData)
        {
            if (playerData == null)
            {
                throw new ArgumentNullException(nameof(playerData));
            }

            playerData.MetaMaterialCount += CurrentRun.MetaMaterialCount;
            CurrentRun = CreateNewRun();
        }

        private RunState CreateNewRun()
        {
            return new RunState(roomPlan.FirstRoomId);
        }
    }
}
