/*
 * 保存一个敌人预制体候选及其在对应出生槽位中的权重。
 */
using System;
using UnityEngine;

[Serializable]
public sealed class WeightedEnemyPrefab
{
    [SerializeField] private GameObject prefab;
    [SerializeField, Min(0f)] private float weight = 1f;

    public GameObject Prefab => prefab;
    public float Weight => weight;
}
