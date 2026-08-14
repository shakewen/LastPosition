/*
 * TestRoom 二维摄像机跟随组件：缓动跟随玩家，始终保留摄像机自身的 Z 深度。
 */
using UnityEngine;

// 管理二维主摄像机对玩家目标的平滑跟随。
public sealed class CameraFollow2D : MonoBehaviour
{
    // 允许在 Inspector 显式指定摄像机应跟随的玩家对象。
    [Header("跟随目标")]
    [SerializeField] private Transform target;
    // 允许在 Inspector 调整摄像机追上玩家所需的缓动时间。
    [Header("摄像机平滑时间")]
    [SerializeField, Range(0.01f, 1f)] private float smoothTime = 0.2f;

    // 保存 SmoothDamp 在连续帧之间使用的速度状态。
    private Vector3 followVelocity;

    // 启用时尝试绑定带有 Player 标签的现有玩家对象。
    private void Awake()
    {
        // 仅在 Inspector 尚未绑定目标时自动查找。
        if (target == null)
        {
            ResolvePlayerTarget();
        }
    }

    // 在所有玩家移动完成后更新摄像机位置。
    private void LateUpdate()
    {
        // 处理运行时丢失目标或 Inspector 未绑定的情况。
        if (target == null)
        {
            ResolvePlayerTarget();
        }

        // 找不到玩家时保持当前位置。
        if (target == null)
        {
            return;
        }

        // 只跟随玩家的二维平面坐标并保持相机深度。
        Vector3 desiredPosition = new Vector3(target.position.x, target.position.y, transform.position.z);
        // 以配置的短缓动时间移动至目标位置。
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref followVelocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
    }

    // 按 Player 标签查找并绑定玩家目标。
    private void ResolvePlayerTarget()
    {
        // 查找当前场景中唯一的玩家标签对象。
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        // 找到玩家时缓存其 Transform。
        if (playerObject != null)
        {
            target = playerObject.transform;
        }
    }
}
