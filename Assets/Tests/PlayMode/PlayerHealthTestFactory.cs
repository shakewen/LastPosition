/*
 * 为 PlayMode 测试创建已注入 Application 生命 Feature 的玩家生命适配器。
 */
using System;
using LastPosition.Application.Combat;
using UnityEngine;

internal static class PlayerHealthTestFactory
{
    public static PlayerHealth AddConfigured(GameObject player)
    {
        if (player == null)
        {
            throw new ArgumentNullException(nameof(player));
        }

        PlayerHealth health = player.AddComponent<PlayerHealth>();
        health.Configure(new PlayerHealthFeatureController(health.MaxHealthConfiguration));
        return health;
    }
}
