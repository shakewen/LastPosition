/*
 * 在玩家靠近地面印记时绘制跟随印记的 F 键交互提示。
 */
using UnityEngine;

[RequireComponent(typeof(PlayerImprintInteractor))]
public sealed class ImprintInteractionPromptView : MonoBehaviour
{
    private const string DefaultPromptText = "按 F 获取印记";

    private PlayerImprintInteractor playerInteractor;

    public bool IsVisible => playerInteractor != null && playerInteractor.HasNearbyPickup;
    public string PromptText => DefaultPromptText;

    private void Awake()
    {
        playerInteractor = GetComponent<PlayerImprintInteractor>();
    }

    private void OnGUI()
    {
        if (!Application.isPlaying || !IsVisible || Camera.main == null)
        {
            return;
        }

        Transform pickup = playerInteractor.NearbyPickupTransform;
        if (pickup == null)
        {
            return;
        }

        Vector3 screenPosition = Camera.main.WorldToScreenPoint(pickup.position + Vector3.up * 0.7f);
        if (screenPosition.z < 0f)
        {
            return;
        }

        const float width = 144f;
        const float height = 28f;
        Rect rect = new Rect(screenPosition.x - width * 0.5f, Screen.height - screenPosition.y - height * 0.5f, width, height);
        Color previousColor = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.72f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(rect, PromptText);
        GUI.color = previousColor;
    }
}
