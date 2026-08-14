/*
 * 定义一套完整的手工锚点出生阵型及其抽取权重。
 */
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class SpawnFormationDefinition
{
    [SerializeField] private string formationId;
    [SerializeField, Min(0f)] private float weight = 1f;
    [SerializeField] private SpawnSlotDefinition[] slots = Array.Empty<SpawnSlotDefinition>();

    public string FormationId => formationId;
    public float Weight => weight;
    public int SlotCount => slots == null ? 0 : slots.Length;
    public IReadOnlyList<SpawnSlotDefinition> Slots => slots;

}
