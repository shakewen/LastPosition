/*
 * 保存正式战斗房间模板的稳定配置入口，不保存运行时对象。
 */
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "LastPosition/Rooms/Room Template", fileName = "RoomTemplate")]
public sealed class RoomTemplateDefinition : ScriptableObject
{
    [Header("模板稳定 ID")]
    [SerializeField] private string templateId = "standard-combat-01";

    [Header("可玩网格原点")]
    [SerializeField] private Vector2 gridOrigin = new Vector2(-9f, -6f);

    [Header("网格单元数量")]
    [SerializeField] private Vector2Int gridSize = new Vector2Int(18, 12);

    [Header("单元尺寸")]
    [SerializeField, Min(0.1f)] private float cellSize = 1f;

    [Header("入口出口方向")]
    [SerializeField] private RoomEntranceDirection entranceDirection;

    [Header("模板权重")]
    [SerializeField, Min(0.01f)] private float templateWeight = 1f;

    [Header("禁止连续重复")]
    [SerializeField] private bool preventConsecutiveRepeat = true;

    [Header("战斗波次")]
    [SerializeField] private CombatWaveDefinition[] waves = Array.Empty<CombatWaveDefinition>();

    public string TemplateId => templateId;
    public Vector2 GridOrigin => gridOrigin;
    public Vector2Int GridSize => gridSize;
    public float CellSize => cellSize;
    public RoomEntranceDirection EntranceDirection => entranceDirection;
    public float TemplateWeight => templateWeight;
    public bool PreventConsecutiveRepeat => preventConsecutiveRepeat;
    public IReadOnlyList<CombatWaveDefinition> Waves => waves;
}
