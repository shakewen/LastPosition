/*
 * 为未迁移场景保留旧输入读取，避免 PlayerCombat 直接依赖 Unity Input。
 */
using UnityEngine;

public static class LegacyPlayerCombatInputReader
{
    public static Vector2 GetMovementDirection()
    {
        return Vector2.ClampMagnitude(
            new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")),
            1f);
    }

    public static Vector2 GetAttackDirection(Transform origin)
    {
        Camera mainCamera = Camera.main;
        if (mainCamera == null)
        {
            return Vector2.zero;
        }

        return mainCamera.ScreenToWorldPoint(Input.mousePosition) - origin.position;
    }

    public static bool IsAttackPressed()
    {
        return Input.GetKeyDown(KeyCode.J);
    }

    public static bool IsAttackReleased()
    {
        return Input.GetKeyUp(KeyCode.J);
    }

    public static bool IsDodgePressed()
    {
        return Input.GetKeyDown(KeyCode.K);
    }

    public static bool IsHealPressed()
    {
        return Input.GetKeyDown(KeyCode.L);
    }
}
