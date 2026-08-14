/*
 * 将一个稳定锚点标识关联到可加权抽取的敌人预制体候选。
 */
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class SpawnSlotDefinition
{
    [SerializeField] private string anchorId;
    [SerializeField] private WeightedEnemyPrefab[] enemyPrefabs = Array.Empty<WeightedEnemyPrefab>();

    public string AnchorId => anchorId;
    public IReadOnlyList<WeightedEnemyPrefab> EnemyPrefabs => enemyPrefabs;
}
