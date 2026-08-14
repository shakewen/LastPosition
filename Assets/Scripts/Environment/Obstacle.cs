// 引入 Unity 组件和对象类型。
/*
 * 表示 TestRoom 中可阻挡寻路、且可选被冲撞破坏的路障。
 */
using UnityEngine;

// 表示可直接摆放在 TestRoom 中的静态路障。
public sealed class Obstacle : MonoBehaviour
{
    // 配置该路障是否可被冲撞精英永久破坏。
    [Header("可破坏路障")]
    [SerializeField] private bool isBreakable;
    // 配置需要在路障消失后重建的静态寻路器。
    [Header("静态寻路器")]
    [SerializeField] private StaticGridPathfinder pathfinder;

    // 防止同一对象在延迟销毁前重复重建网格。
    private bool destroyedByCharge;

    // 提供路障可破坏状态的只读访问。
    public bool IsBreakable => isBreakable;

    // 尝试响应冲撞精英发起的破坏请求。
    public bool TryDestroyByCharge()
    {
        // 拒绝不可破坏路障和已经处理过的重复请求。
        if (!isBreakable || destroyedByCharge)
        {
            // 报告本次请求未产生永久场景变化。
            return false;
        }

        // 标记当前对象已接受破坏请求。
        destroyedByCharge = true;
        // 读取同一对象上的二维碰撞体。
        Collider2D obstacleCollider = GetComponent<Collider2D>();
        // 在重建网格前先移除其静态阻塞效果。
        if (obstacleCollider != null)
        {
            // 禁用碰撞体以让本次 Rebuild 看到通行状态。
            obstacleCollider.enabled = false;
        }

        // 在未配置引用时查找场景中唯一的静态寻路器。
        if (pathfinder == null)
        {
            // 获取当前已加载场景中的第一个寻路器。
            pathfinder = FindFirstObjectByType<StaticGridPathfinder>();
        }

        // 只在存在寻路器时重建静态网格。
        if (pathfinder != null)
        {
            // 反映路障永久消失后的场景几何。
            pathfinder.Rebuild();
        }

        // 在 Play Mode 中延迟销毁以保持 Unity 运行时生命周期。
        if (Application.isPlaying)
        {
            // 在当前帧结束时永久销毁路障对象。
            Destroy(gameObject);
        }
        else
        {
            // 在 EditMode 测试中立即销毁以遵守 Unity 编辑器限制。
            DestroyImmediate(gameObject);
        }
        // 报告本次请求已生效。
        return true;
    }
}
