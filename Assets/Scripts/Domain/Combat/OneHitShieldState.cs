/*
 * 保存可在指定时间内抵消一次伤害的纯领域护盾状态。
 */
using System;

namespace LastPosition.Domain.Combat
{
    public sealed class OneHitShieldState
    {
        private float expiresAt = float.NegativeInfinity;

        public bool IsActive(float currentTime)
        {
            return currentTime < expiresAt;
        }

        public float GetRemainingTime(float currentTime)
        {
            return Math.Max(0f, expiresAt - currentTime);
        }

        public void Grant(float currentTime, float duration)
        {
            if (float.IsNaN(currentTime) || float.IsInfinity(currentTime) || float.IsNaN(duration) || float.IsInfinity(duration))
            {
                expiresAt = float.NegativeInfinity;
                return;
            }

            expiresAt = currentTime + Math.Max(0f, duration);
        }

        public bool TryAbsorb(float currentTime)
        {
            if (!IsActive(currentTime))
            {
                expiresAt = float.NegativeInfinity;
                return false;
            }

            expiresAt = float.NegativeInfinity;
            return true;
        }
    }
}
