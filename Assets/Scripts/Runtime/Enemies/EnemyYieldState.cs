/*
 * 根据移动意图与实际速度记录堵塞，并在阈值后给出短暂让行状态。
 */
using UnityEngine;

public readonly struct EnemyYieldSettings
{
    public readonly float StuckTimeout;
    public readonly float BlockedSpeedThreshold;
    public readonly float YieldDuration;
    public readonly float YieldRetryInterval;

    public EnemyYieldSettings(float stuckTimeout, float blockedSpeedThreshold, float yieldDuration, float yieldRetryInterval)
    {
        StuckTimeout = Mathf.Max(0f, stuckTimeout);
        BlockedSpeedThreshold = Mathf.Max(0f, blockedSpeedThreshold);
        YieldDuration = Mathf.Max(0f, yieldDuration);
        YieldRetryInterval = Mathf.Max(0f, yieldRetryInterval);
    }
}

public sealed class EnemyYieldState
{
    private float blockedDuration;
    private float yieldRemaining;
    private float retryRemaining;

    public bool IsYielding => yieldRemaining > 0f;

    public bool Tick(bool wantsToMove, float actualSpeed, float deltaTime, EnemyYieldSettings settings)
    {
        float elapsed = Mathf.Max(0f, deltaTime);
        if (yieldRemaining > 0f)
        {
            yieldRemaining = Mathf.Max(0f, yieldRemaining - elapsed);
            if (yieldRemaining <= 0f)
            {
                retryRemaining = settings.YieldRetryInterval;
            }

            return IsYielding;
        }

        retryRemaining = Mathf.Max(0f, retryRemaining - elapsed);
        if (!wantsToMove || actualSpeed > settings.BlockedSpeedThreshold)
        {
            blockedDuration = 0f;
            return false;
        }

        if (retryRemaining > 0f)
        {
            return false;
        }

        blockedDuration += elapsed;
        if (blockedDuration + 0.0001f < settings.StuckTimeout)
        {
            return false;
        }

        blockedDuration = 0f;
        yieldRemaining = settings.YieldDuration;
        if (yieldRemaining <= 0f)
        {
            retryRemaining = settings.YieldRetryInterval;
        }

        return IsYielding;
    }
}
