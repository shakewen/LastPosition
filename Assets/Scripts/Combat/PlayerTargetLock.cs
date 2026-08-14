/*
 * 自动锁定范围内最近敌人，并以黄色四角括号标识当前目标。
 */
using UnityEngine;

// 管理玩家攻击锁定，不参与敌人或投射物业务逻辑。
public sealed class PlayerTargetLock : MonoBehaviour
{
    [Header("锁定范围")]
    [SerializeField, Min(1f)] private float lockRange = 8f;
    [Header("锁定切换差值")]
    [SerializeField, Min(0f)] private float retargetDistanceDelta;
    [Header("锁定标识缩放")]
    [SerializeField, Range(0.5f, 2f)] private float markerScale = 1f;

    private Transform currentTarget;

    // 提供当前有效锁定目标。
    public Transform CurrentTarget => currentTarget;

    private void Update()
    {
        // 每帧选择当前范围内最近目标。
        RefreshTarget();
    }

    // 刷新并返回当前最近的有效敌人目标。
    public void RefreshTarget()
    {
        // 初始化最近距离为锁定半径平方。
        float bestDistanceSquared = lockRange * lockRange;
        // 默认没有锁定目标。
        Transform bestTarget = null;
        // 读取场景中全部敌人碰撞体。
        Collider2D[] candidates = Physics2D.OverlapCircleAll(transform.position, lockRange, LayerMask.GetMask("Enemy", "EnemyBody"));
        // 遍历候选敌人。
        for (int index = 0; index < candidates.Length; index++)
        {
            // 读取当前候选。
            Collider2D candidate = candidates[index];
            // 跳过空引用。
            if (candidate == null)
            {
                continue;
            }

            // 计算玩家至候选中心的距离。
            float distanceSquared = ((Vector2)candidate.transform.position - (Vector2)transform.position).sqrMagnitude;
            // 保留当前最近目标；相同距离时不做不稳定切换。
            if (distanceSquared >= bestDistanceSquared)
            {
                continue;
            }

            // 记录新的最近目标。
            bestDistanceSquared = distanceSquared;
            bestTarget = candidate.transform;
        }

        // 当前目标比候选更近时按配置差值保留，零值即始终最近。
        if (currentTarget != null && bestTarget != null && currentTarget != bestTarget)
        {
            float currentDistance = Vector2.Distance(transform.position, currentTarget.position);
            float candidateDistance = Vector2.Distance(transform.position, bestTarget.position);
            if (candidateDistance + retargetDistanceDelta >= currentDistance)
            {
                bestTarget = currentTarget;
            }
        }

        // 写入当前锁定目标。
        currentTarget = bestTarget;
    }

    // 返回攻击应优先使用的锁定方向。
    public Vector2 GetLockedDirection()
    {
        // 没有锁定目标时返回零方向。
        if (currentTarget == null)
        {
            return Vector2.zero;
        }

        // 返回玩家指向锁定目标的方向。
        return currentTarget.position - transform.position;
    }

    private void OnGUI()
    {
        // 非播放或无目标时不显示标识。
        if (!Application.isPlaying || currentTarget == null || Camera.main == null)
        {
            return;
        }

        // 将锁定目标转换为屏幕坐标。
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(currentTarget.position);
        // 镜头后方的目标不显示标识。
        if (screenPosition.z < 0f)
        {
            return;
        }

        // 计算缩放后的标识外框尺寸。
        float size = 36f * markerScale;
        // 计算四角线段的长度。
        float cornerLength = size * 0.35f;
        // 计算四角线段的粗细。
        float lineWidth = Mathf.Max(1f, 2.5f * markerScale);
        // 将屏幕坐标转换为 OnGUI 左上原点坐标。
        Rect bounds = new Rect(screenPosition.x - size, Screen.height - screenPosition.y - size, size * 2f, size * 2f);
        // 缓存绘制前颜色。
        Color previousColor = GUI.color;
        // 使用黄色绘制四角线框。
        GUI.color = Color.yellow;
        // 绘制不依赖字体字形的锁定标识。
        DrawCornerFrame(bounds, cornerLength, lineWidth);
        // 恢复绘制前颜色。
        GUI.color = previousColor;
    }

    // 用内置白纹理绘制四个直角线框。
    private static void DrawCornerFrame(Rect bounds, float cornerLength, float lineWidth)
    {
        // 读取 Unity 内置白纹理作为线段像素源。
        Texture2D lineTexture = Texture2D.whiteTexture;
        // 绘制左上角水平线。
        GUI.DrawTexture(new Rect(bounds.xMin, bounds.yMin, cornerLength, lineWidth), lineTexture);
        // 绘制左上角垂直线。
        GUI.DrawTexture(new Rect(bounds.xMin, bounds.yMin, lineWidth, cornerLength), lineTexture);
        // 绘制右上角水平线。
        GUI.DrawTexture(new Rect(bounds.xMax - cornerLength, bounds.yMin, cornerLength, lineWidth), lineTexture);
        // 绘制右上角垂直线。
        GUI.DrawTexture(new Rect(bounds.xMax - lineWidth, bounds.yMin, lineWidth, cornerLength), lineTexture);
        // 绘制左下角水平线。
        GUI.DrawTexture(new Rect(bounds.xMin, bounds.yMax - lineWidth, cornerLength, lineWidth), lineTexture);
        // 绘制左下角垂直线。
        GUI.DrawTexture(new Rect(bounds.xMin, bounds.yMax - cornerLength, lineWidth, cornerLength), lineTexture);
        // 绘制右下角水平线。
        GUI.DrawTexture(new Rect(bounds.xMax - cornerLength, bounds.yMax - lineWidth, cornerLength, lineWidth), lineTexture);
        // 绘制右下角垂直线。
        GUI.DrawTexture(new Rect(bounds.xMax - lineWidth, bounds.yMax - cornerLength, lineWidth, cornerLength), lineTexture);
    }
}
