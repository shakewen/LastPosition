/*
 * 汇集手工配置的标准战斗房间引用，并按稳定 ID 查询已有出生锚点。
 */
using UnityEngine;

public sealed class StandardCombatRoomTemplate : MonoBehaviour
{
    [Header("房间模板数据")]
    [SerializeField] private RoomTemplateDefinition definition;

    [Header("入口锚点")]
    [SerializeField] private Transform entrance;

    [Header("出口锚点")]
    [SerializeField] private Transform exit;

    [Header("敌人出生锚点")]
    [SerializeField] private SpawnAnchor[] spawnAnchors;

    [Header("出口门")]
    [SerializeField] private CombatRoomExitGate exitGate;

    [Header("静态导航")]
    [SerializeField] private StaticAStarNavigation navigation;

    public RoomTemplateDefinition Definition => definition;
    public Transform Entrance => entrance;
    public Transform Exit => exit;
    public CombatRoomExitGate ExitGate => exitGate;
    public StaticAStarNavigation Navigation => navigation;

    public bool TryGetSpawnAnchor(string anchorId, out Transform anchor)
    {
        if (spawnAnchors != null)
        {
            for (int index = 0; index < spawnAnchors.Length; index++)
            {
                SpawnAnchor item = spawnAnchors[index];
                if (item != null && item.AnchorId == anchorId)
                {
                    anchor = item.transform;
                    return true;
                }
            }
        }

        anchor = null;
        return false;
    }
}
