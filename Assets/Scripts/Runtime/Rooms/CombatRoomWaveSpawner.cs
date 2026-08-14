/*
 * 根据一个已选 SpawnSlot 抽取敌人 Prefab，并生成配置完成的正式敌人实例。
 */
using System;
using System.Collections.Generic;
using UnityEngine;

public static class CombatRoomWaveSpawner
{
    public static bool TrySpawn(
        StandardCombatRoomTemplate room,
        Transform player,
        System.Random random,
        SpawnSlotDefinition slot,
        out EnemyHealth health,
        out string error)
    {
        health = null;
        if (room == null || slot == null || !room.TryGetSpawnAnchor(slot.AnchorId, out Transform anchor))
        {
            error = "SpawnSlot 缺少有效的场景 SpawnAnchor。";
            return false;
        }

        GameObject prefab = SelectPrefab(slot.EnemyPrefabs, random);
        if (prefab == null)
        {
            error = "SpawnSlot 缺少有效的敌人 Prefab。";
            return false;
        }

        if (prefab.GetComponent<EnemyRuntime>() == null)
        {
            error = "敌人 Prefab 必须挂载 EnemyRuntime。";
            return false;
        }

        GameObject enemyObject = UnityEngine.Object.Instantiate(prefab, anchor.position, anchor.rotation);
        EnemyRuntime runtime = enemyObject.GetComponent<EnemyRuntime>();
        runtime.Configure(player, room.Navigation);

        health = enemyObject.GetComponent<EnemyHealth>();
        if (health == null)
        {
            UnityEngine.Object.Destroy(enemyObject);
            error = "敌人 Prefab 必须挂载 EnemyHealth。";
            return false;
        }

        enemyObject.GetComponent<EnemyLifecycleEffect>()?.PlaySpawn();
        error = string.Empty;
        return true;
    }

    private static GameObject SelectPrefab(IReadOnlyList<WeightedEnemyPrefab> candidates, System.Random random)
    {
        if (candidates == null || random == null)
        {
            return null;
        }

        float totalWeight = 0f;
        for (int index = 0; index < candidates.Count; index++)
        {
            WeightedEnemyPrefab candidate = candidates[index];
            if (candidate != null && candidate.Prefab != null && candidate.Weight > 0f)
            {
                totalWeight += candidate.Weight;
            }
        }

        if (totalWeight <= 0f)
        {
            return null;
        }

        float selected = (float)(random.NextDouble() * totalWeight);
        float cumulativeWeight = 0f;
        for (int index = 0; index < candidates.Count; index++)
        {
            WeightedEnemyPrefab candidate = candidates[index];
            if (candidate == null || candidate.Prefab == null || candidate.Weight <= 0f)
            {
                continue;
            }

            cumulativeWeight += candidate.Weight;
            if (selected < cumulativeWeight)
            {
                return candidate.Prefab;
            }
        }

        return null;
    }
}
