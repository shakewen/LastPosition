/*
 * 管理玩家生命、无敌与一次性护盾的 Application 层确定性状态。
 */
using System;
using LastPosition.Domain.Combat;

namespace LastPosition.Application.Combat
{
    public sealed class PlayerHealthFeatureController
    {
        private readonly HealthState healthState;
        private readonly OneHitShieldState oneHitShield = new OneHitShieldState();
        private float hitInvulnerabilityEndTime = float.NegativeInfinity;
        private float dodgeInvulnerabilityEndTime = float.NegativeInfinity;

        public PlayerHealthFeatureController(int maxHealth)
        {
            healthState = new HealthState(maxHealth);
        }

        public int MaxHealth => healthState.Max;
        public int CurrentHealth => healthState.Current;
        public int LastDamageAmount { get; private set; }
        public bool IsDead => healthState.IsDead;
        public bool IsFullHealth => healthState.IsFull;
        public float HitInvulnerabilityEndTime => hitInvulnerabilityEndTime;

        public bool IsHitInvulnerable(float currentTime)
        {
            return IsFinite(currentTime) && currentTime < hitInvulnerabilityEndTime;
        }

        public bool IsDodgeInvulnerable(float currentTime)
        {
            return IsFinite(currentTime) && currentTime < dodgeInvulnerabilityEndTime;
        }

        public bool HasOneHitShield(float currentTime)
        {
            return IsFinite(currentTime) && oneHitShield.IsActive(currentTime);
        }

        public float GetOneHitShieldRemainingTime(float currentTime)
        {
            return IsFinite(currentTime) ? oneHitShield.GetRemainingTime(currentTime) : 0f;
        }

        public bool TryTakeDamage(int damage, float currentTime, float hitInvulnerabilityDuration)
        {
            if (damage <= 0 || !IsFinite(currentTime) || !IsFinite(hitInvulnerabilityDuration) || IsDead || IsHitInvulnerable(currentTime) || IsDodgeInvulnerable(currentTime))
            {
                return false;
            }

            if (oneHitShield.TryAbsorb(currentTime) || !healthState.TryApplyDamage(damage))
            {
                return false;
            }

            LastDamageAmount = damage;
            hitInvulnerabilityEndTime = currentTime + Math.Max(0f, hitInvulnerabilityDuration);
            return true;
        }

        public bool TryRestoreHealth(int amount)
        {
            return healthState.TryRestore(amount);
        }

        public void GrantDodgeInvulnerability(float currentTime, float duration)
        {
            dodgeInvulnerabilityEndTime = GetEndTime(currentTime, duration);
        }

        public void GrantOneHitShield(float currentTime, float duration)
        {
            oneHitShield.Grant(currentTime, duration);
        }

        private static float GetEndTime(float currentTime, float duration)
        {
            return IsFinite(currentTime) && IsFinite(duration)
                ? currentTime + Math.Max(0f, duration)
                : float.NegativeInfinity;
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
