/*
 * 读取 Unity 输入并把用牌意图交给 PlayerCombat，隔离输入设备与战斗执行。
 */
using UnityEngine;

public sealed class PlayerCombatInputAdapter : MonoBehaviour
{
    [SerializeField] private PlayerCombat playerCombat;
    [SerializeField] private Camera aimCamera;
    [SerializeField] private bool externalInputEnabled;

    public PlayerCombat PlayerCombat => playerCombat;
    public Camera AimCamera => aimCamera;
    public bool IsExternalInputEnabled => externalInputEnabled;

    public void Configure(PlayerCombat configuredPlayerCombat, Camera configuredAimCamera)
    {
        playerCombat = configuredPlayerCombat;
        aimCamera = configuredAimCamera;
    }

    public void SetExternalInputEnabled(bool enabled)
    {
        externalInputEnabled = enabled;
    }

    private void Update()
    {
        if (!externalInputEnabled || playerCombat == null)
        {
            return;
        }

        Vector2 movementDirection = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        movementDirection = Vector2.ClampMagnitude(movementDirection, 1f);
        Vector2 attackDirection = GetAttackDirection();

        bool chargeableAttack = playerCombat.HasChargeableAttack();
        if (Input.GetKeyDown(KeyCode.J) && chargeableAttack)
        {
            playerCombat.BeginAttackCharge();
        }

        if (Input.GetKeyUp(KeyCode.J))
        {
            playerCombat.HandleAttackReleased(attackDirection);
        }

        playerCombat.HandleCardInput(
            Input.GetKeyDown(KeyCode.J) && !chargeableAttack,
            Input.GetKeyDown(KeyCode.K),
            Input.GetKeyDown(KeyCode.L),
            attackDirection,
            movementDirection);
    }

    private Vector2 GetAttackDirection()
    {
        if (aimCamera == null)
        {
            return Vector2.zero;
        }

        Vector3 mouseWorldPosition = aimCamera.ScreenToWorldPoint(Input.mousePosition);
        return mouseWorldPosition - playerCombat.transform.position;
    }
}
