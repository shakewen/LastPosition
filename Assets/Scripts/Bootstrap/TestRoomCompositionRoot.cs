/*
 * 显式装配 TestRoom 的玩家输入、印记与战斗房，不承担玩法规则或场景搜索。
 */
using UnityEngine;
using LastPosition.Application.Combat;

public sealed class TestRoomCompositionRoot : GameCompositionRoot
{
    [Header("玩家战斗")]
    [SerializeField] private PlayerCombat playerCombat;

    [Header("玩家生命")]
    [SerializeField] private PlayerHealth playerHealth;

    [Header("玩家输入")]
    [SerializeField] private PlayerCombatInputAdapter playerInput;

    [Header("瞄准相机")]
    [SerializeField] private Camera aimCamera;

    [Header("玩家印记交互")]
    [SerializeField] private PlayerImprintInteractor imprintInteractor;

    [Header("玩家印记集合")]
    [SerializeField] private PlayerImprintCollection imprintCollection;

    [Header("标准战斗房")]
    [SerializeField] private CombatRoomWaveController combatRoom;

    protected override bool TryComposeFeatures(out string error)
    {
        if (playerCombat == null || playerHealth == null || playerInput == null || aimCamera == null || imprintInteractor == null || imprintCollection == null || combatRoom == null)
        {
            error = "TestRoomCompositionRoot 缺少 playerCombat、playerHealth、playerInput、aimCamera、imprintInteractor、imprintCollection 或 combatRoom 引用。";
            return false;
        }

        playerHealth.Configure(new PlayerHealthFeatureController(playerHealth.MaxHealthConfiguration));
        playerInput.Configure(playerCombat, aimCamera);
        playerCombat.SetLegacyInputEnabled(false);
        playerInput.SetExternalInputEnabled(true);
        combatRoom.ConfigurePlayer(playerCombat.transform);
        error = string.Empty;
        return true;
    }

    protected override void ReleaseComposition()
    {
        playerInput.SetExternalInputEnabled(false);
    }
}
