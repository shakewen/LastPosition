/*
 * 保存玩家生命的纯数值状态，统一处理伤害、恢复和死亡边界。
 */
using System;

namespace LastPosition.Domain.Combat
{
    public sealed class HealthState
    {
        public HealthState(int max)
        {
            Max = Math.Max(1, max);
            Current = Max;
        }

        public int Max { get; }
        public int Current { get; private set; }
        public bool IsDead => Current <= 0;
        public bool IsFull => Current >= Max;

        public bool TryApplyDamage(int amount)
        {
            if (amount <= 0 || IsDead)
            {
                return false;
            }

            Current = Math.Max(0, Current - amount);
            return true;
        }

        public bool TryRestore(int amount)
        {
            if (amount <= 0 || IsDead || IsFull)
            {
                return false;
            }

            Current = Math.Min(Max, Current + amount);
            return true;
        }
    }
}
