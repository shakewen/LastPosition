/*
 * 在 TestRoom 左上角绘制两类敌人和玩家的只读开发信息。
 */
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

// 在测试房显示只读战斗状态，不参与任何业务逻辑。
public sealed class TestRoomDebugHUD : MonoBehaviour
{
    // 定义允许显示开发信息的唯一场景名。
    private const string TestRoomSceneName = "TestRoom";

    // 配置整块开发信息的缩放。
    [Header("调试 HUD 整体缩放")]
    [SerializeField, Range(0.5f, 2f)] private float uiScale = 1f;
    // 配置左上角绘制边距。
    [Header("左上角边距")]
    [SerializeField] private Vector2 screenOffset = new Vector2(16f, 16f);
    // 配置相邻信息行的基础间距。
    [Header("信息行间距")]
    [SerializeField, Min(12f)] private float lineHeight = 20f;

    // 缓存场景玩家生命组件。
    private PlayerHealth playerHealth;

    // 判断当前活动场景是否允许 HUD 显示。
    public bool IsVisibleInActiveScene => Application.isPlaying && SceneManager.GetActiveScene().name == TestRoomSceneName;

    // 在 GUI 阶段绘制当前开发信息。
    private void OnGUI()
    {
        // 非测试房时不绘制任何内容。
        if (!IsVisibleInActiveScene)
        {
            // 结束本次 GUI 绘制。
            return;
        }

        // 补充尚未缓存的玩家生命组件。
        ResolvePlayerHealth();
        // 计算当前缩放后的行高。
        float scaledLineHeight = lineHeight * uiScale;
        // 初始化第一行的纵坐标。
        float y = screenOffset.y;
        // 绘制玩家当前生命和无敌信息。
        DrawLine(new Rect(screenOffset.x, y, Screen.width - screenOffset.x * 2f, scaledLineHeight), GetPlayerText(), Color.white);
        // 移动到下一行。
        y += scaledLineHeight;

        // 读取场景中的两类敌人。
        EnemyController[] enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);
        // 逐个绘制敌人的只读状态。
        for (int index = 0; index < enemies.Length; index++)
        {
            // 读取当前敌人。
            EnemyController enemy = enemies[index];
            // 跳过空引用。
            if (enemy == null)
            {
                // 继续绘制下一名敌人。
                continue;
            }

            // 绘制当前敌人状态。
            DrawLine(new Rect(screenOffset.x, y, Screen.width - screenOffset.x * 2f, scaledLineHeight), GetEnemyText(enemy), GetStateColor(enemy.DebugState));
            // 移动到下一行。
            y += scaledLineHeight;
        }
    }

    // 在缺少缓存时按 Player 标签解析玩家生命组件。
    private void ResolvePlayerHealth()
    {
        // 保留已找到的玩家生命组件。
        if (playerHealth != null)
        {
            // 结束本次解析。
            return;
        }

        // 查找场景中的玩家对象。
        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        // 玩家存在时读取其生命组件。
        if (playerObject != null)
        {
            // 缓存玩家生命组件。
            playerHealth = playerObject.GetComponent<PlayerHealth>();
        }
    }

    // 生成玩家的只读调试文字。
    private string GetPlayerText()
    {
        // 未找到玩家时报告缺失配置。
        if (playerHealth == null)
        {
            // 返回缺失提示。
            return "玩家：未找到 PlayerHealth";
        }

        // 计算受伤无敌剩余秒数。
        float invulnerabilityRemaining = Mathf.Max(0f, playerHealth.HitInvulnerabilityEndTime - Time.time);
        // 返回玩家生命和最后有效伤害。
        return $"玩家 生命 {playerHealth.CurrentHealth}/{playerHealth.MaxHealth}  最后伤害 {playerHealth.LastDamageAmount}  受伤无敌 {invulnerabilityRemaining:F1}s";
    }

    // 生成单名敌人的只读调试文字。
    private static string GetEnemyText(EnemyController enemy)
    {
        // 创建当前敌人的文字缓冲。
        StringBuilder text = new StringBuilder();
        // 写入敌人名称、类型和状态。
        text.Append(enemy.name).Append("  ").Append(enemy.DebugEnemyType).Append("  ").Append(enemy.DebugState);
        // 写入当前目标坐标。
        text.Append("  目标 ").Append(enemy.DebugTargetPosition.ToString("F1"));
        // 存在锁点时补充锁点坐标。
        if (enemy.HasDebugLockedDashTarget)
        {
            // 写入锁点坐标。
            text.Append("  锁点 ").Append(enemy.DebugLockedDashTarget.ToString("F1"));
        }

        // 返回组合后的敌人文字。
        return text.ToString();
    }

    // 绘制带状态颜色的一行文字。
    private static void DrawLine(Rect rect, string text, Color color)
    {
        // 缓存绘制前的文字颜色。
        Color previousColor = GUI.contentColor;
        // 设置当前状态颜色。
        GUI.contentColor = color;
        // 绘制当前信息行。
        GUI.Label(rect, text);
        // 恢复绘制前颜色。
        GUI.contentColor = previousColor;
    }

    // 返回当前状态对应的灰盒可读颜色。
    private static Color GetStateColor(EnemyDebugState state)
    {
        // 前摇与冲刺使用醒目的暖色。
        if (state == EnemyDebugState.RangedWindup || state == EnemyDebugState.MeleeDashWindup || state == EnemyDebugState.MeleeDashing)
        {
            // 返回暖色。
            return new Color(1f, 0.45f, 0.3f);
        }

        // 追击与游走使用冷色。
        if (state == EnemyDebugState.MeleeChasing || state == EnemyDebugState.MeleeLastKnown || state == EnemyDebugState.MeleeWandering)
        {
            // 返回冷色。
            return new Color(0.45f, 0.8f, 1f);
        }

        // 其他状态保持白色。
        return Color.white;
    }
}
