/*
 * 只切换已配置出口阻挡体与开放视觉节点，不参与刷怪或清场决策。
 */
using UnityEngine;

public sealed class CombatRoomExitGate : MonoBehaviour
{
    [Header("出口阻挡碰撞体")]
    [SerializeField] private Collider2D blocker;

    [Header("开放后显示物体")]
    [SerializeField] private GameObject openVisual;

    public bool IsOpen => blocker == null || !blocker.enabled;

    public void Close()
    {
        if (blocker != null)
        {
            blocker.enabled = true;
        }

        if (openVisual != null)
        {
            openVisual.SetActive(false);
        }
    }

    public void Open()
    {
        if (blocker != null)
        {
            blocker.enabled = false;
        }

        if (openVisual != null)
        {
            openVisual.SetActive(true);
        }
    }
}
