// 引入 Unity 基础组件类型。
/*
 * 读取玩家输入，并通过 Rigidbody2D 驱动俯视角移动。
 */
using UnityEngine;

// 读取旧 Input Manager 输入并驱动俯视角 2D 移动。
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PlayerModel))]
public sealed class PlayerController : MonoBehaviour
{
    // 缓存玩家刚体。
    private Rigidbody2D rigidbody2D;
    // 缓存玩家运行时状态。
    private PlayerModel playerModel;
    private PlayerImprintInteractor imprintInteractor;
    private PlayerCombat playerCombat;
    // 保存本帧归一化后的移动输入。
    private Vector2 movementInput;

    // 获取必需组件并强制玩家自身不受重力影响。
    private void Awake()
    {
        // 读取同物体上的刚体。
        rigidbody2D = GetComponent<Rigidbody2D>();
        // 读取同物体上的玩家模型。
        playerModel = GetComponent<PlayerModel>();
        imprintInteractor = GetComponent<PlayerImprintInteractor>();
        playerCombat = GetComponent<PlayerCombat>();
        // 缺少必需组件时停止控制器，避免空引用。
        if (rigidbody2D == null || playerModel == null)
        {
            // 输出可定位的配置错误。
            Debug.LogError($"{nameof(PlayerController)} 缺少 Rigidbody2D 或 PlayerModel 组件。", this);
            // 禁用无效组件。
            enabled = false;
            // 结束初始化。
            return;
        }

        // 即使场景设置被改动，玩家也保持零重力。
        rigidbody2D.gravityScale = 0f;
        // 在渲染帧之间插值物理位置，避免摄像机跟随离散物理步进产生抖动。
        rigidbody2D.interpolation = RigidbodyInterpolation2D.Interpolate;
    }

    // 在渲染帧采样旧 Input Manager 的 WASD 映射。
    private void Update()
    {
        if (imprintInteractor != null && imprintInteractor.IsChoiceOpen)
        {
            movementInput = Vector2.zero;
            return;
        }

        // 读取水平与垂直轴。
        movementInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        // 限制斜向移动速度不超过直向速度。
        movementInput = Vector2.ClampMagnitude(movementInput, 1f);
    }

    // 在物理帧应用平面速度。
    private void FixedUpdate()
    {
        // 死亡后立即停止移动。
        if (!playerModel.IsAlive || (imprintInteractor != null && imprintInteractor.IsChoiceOpen))
        {
            // 清除现有物理速度。
            rigidbody2D.velocity = Vector2.zero;
            // 不再处理输入。
            return;
        }

        // 按配置速度沿二维输入移动。
        rigidbody2D.velocity = movementInput * playerModel.MoveSpeed * (playerCombat == null ? 1f : playerCombat.MoveSpeedMultiplier);
    }
}
