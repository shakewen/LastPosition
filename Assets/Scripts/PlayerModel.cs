// 引入 Unity 基础组件类型。
/*
 * 保存玩家的移动速度与存活状态。
 */
using UnityEngine;

// 保存玩家移动速度与存活状态。
public sealed class PlayerModel : MonoBehaviour
{
    // 配置俯视角移动速度。
    [Header("移动速度")]
    [SerializeField] private float moveSpeed = 6f;
    // 保存玩家是否仍可移动。
    [Header("初始存活状态")]
    [SerializeField] private bool isAlive = true;

    // 提供非负移动速度只读访问。
    public float MoveSpeed => moveSpeed;
    // 提供玩家存活状态只读访问。
    public bool IsAlive => isAlive;

    // 初始化有效移动速度与存活状态。
    private void Awake()
    {
        // 避免 Inspector 填入负移动速度。
        moveSpeed = Mathf.Max(0f, moveSpeed);
        // 场景创建或重载时恢复存活状态。
        isAlive = true;
    }

    // 标记玩家死亡并停止后续移动。
    public void MarkDead()
    {
        // 切换为不可移动状态。
        isAlive = false;
    }
}
