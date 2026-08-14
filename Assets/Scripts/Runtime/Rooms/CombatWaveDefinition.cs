/*
 * 描述单个战斗波次的数量、延迟和完整阵型候选。
 */
using System;
using UnityEngine;

[Serializable]
public sealed class CombatWaveDefinition
{
    [Header("最少敌人数量")]
    [SerializeField, Min(1)] private int minimumEnemyCount = 1;

    [Header("最多敌人数量")]
    [SerializeField, Min(1)] private int maximumEnemyCount = 1;

    [Header("激活延迟")]
    [SerializeField, Min(0f)] private float activationDelay;

    [Header("完整阵型候选")]
    [SerializeField] private SpawnFormationDefinition[] formations = Array.Empty<SpawnFormationDefinition>();

    public int MinimumEnemyCount => minimumEnemyCount;
    public int MaximumEnemyCount => maximumEnemyCount;
    public float ActivationDelay => activationDelay;

    public bool Validate(out string error)
    {
        if (minimumEnemyCount < 1)
        {
            error = "minimumEnemyCount must be at least 1.";
            return false;
        }

        if (maximumEnemyCount < minimumEnemyCount)
        {
            error = "maxEnemyCount must be greater than or equal to minimumEnemyCount.";
            return false;
        }

        if (formations == null || formations.Length == 0)
        {
            error = "At least one formation is required.";
            return false;
        }

        bool hasSelectableFormation = false;
        for (int index = 0; index < formations.Length; index++)
        {
            SpawnFormationDefinition formation = formations[index];
            if (formation == null || formation.Weight <= 0f)
            {
                continue;
            }

            hasSelectableFormation = true;
            if (formation.SlotCount < maximumEnemyCount)
            {
                error = "maxEnemyCount exceeds the selected formation slot count.";
                return false;
            }
        }

        if (!hasSelectableFormation)
        {
            error = "At least one formation must have a positive weight.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    public SpawnFormationDefinition SelectFormation(System.Random random)
    {
        if (random == null)
        {
            throw new ArgumentNullException(nameof(random));
        }

        float totalWeight = 0f;
        for (int index = 0; index < formations.Length; index++)
        {
            SpawnFormationDefinition formation = formations[index];
            if (formation != null && formation.Weight > 0f)
            {
                totalWeight += formation.Weight;
            }
        }

        if (totalWeight <= 0f)
        {
            return null;
        }

        float selection = (float)(random.NextDouble() * totalWeight);
        float cumulativeWeight = 0f;
        SpawnFormationDefinition lastSelectableFormation = null;
        for (int index = 0; index < formations.Length; index++)
        {
            SpawnFormationDefinition formation = formations[index];
            if (formation == null || formation.Weight <= 0f)
            {
                continue;
            }

            lastSelectableFormation = formation;
            cumulativeWeight += formation.Weight;
            if (selection < cumulativeWeight)
            {
                return formation;
            }
        }

        return lastSelectableFormation;
    }
}
