/*
 * 为手工摆放的敌人出生点提供稳定 ID，不生成或移动场景对象。
 */
using UnityEngine;

public sealed class SpawnAnchor : MonoBehaviour
{
    [Header("锚点稳定 ID")]
    [SerializeField] private string anchorId;

    public string AnchorId => anchorId;
}
