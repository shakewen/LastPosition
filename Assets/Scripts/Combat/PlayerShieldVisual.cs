/*
 * 根据玩家一次性护盾状态显示白色护盾环，并在结束前闪烁提示。
 */
using UnityEngine;

public sealed class PlayerShieldVisual : MonoBehaviour
{
    [Header("护盾半径")]
    [SerializeField, Min(0.1f)] private float radius = 0.8f;
    [Header("护盾线宽")]
    [SerializeField, Min(0.01f)] private float lineWidth = 0.05f;
    [Header("护盾圆环精度")]
    [SerializeField, Range(8, 64)] private int segmentCount = 32;
    [Header("结束前闪烁时间")]
    [SerializeField, Min(0f)] private float blinkLeadTime = 1f;
    [Header("闪烁间隔")]
    [SerializeField, Min(0.05f)] private float blinkInterval = 0.15f;
    [Header("护盾颜色")]
    [SerializeField] private Color shieldColor = Color.white;
    [Header("护盾排序层级")]
    [SerializeField] private int sortingOrder = 10;

    private PlayerHealth playerHealth;
    private LineRenderer shieldRenderer;

    public bool IsVisible => shieldRenderer != null && shieldRenderer.enabled;
    public bool IsBlinking { get; private set; }

    private void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        shieldRenderer = GetComponent<LineRenderer>();
        if (shieldRenderer == null)
        {
            shieldRenderer = gameObject.AddComponent<LineRenderer>();
        }

        ConfigureRenderer();
        SetVisible(false);
    }

    private void Update()
    {
        if (playerHealth == null || !playerHealth.HasOneHitShield)
        {
            IsBlinking = false;
            SetVisible(false);
            return;
        }

        float remainingTime = playerHealth.OneHitShieldRemainingTime;
        IsBlinking = remainingTime <= blinkLeadTime;
        bool shouldShow = !IsBlinking || Mathf.FloorToInt(Time.time / blinkInterval) % 2 == 0;
        SetVisible(shouldShow);
    }

    private void ConfigureRenderer()
    {
        segmentCount = Mathf.Clamp(segmentCount, 8, 64);
        radius = Mathf.Max(0.1f, radius);
        lineWidth = Mathf.Max(0.01f, lineWidth);
        blinkInterval = Mathf.Max(0.05f, blinkInterval);
        shieldRenderer.useWorldSpace = false;
        shieldRenderer.loop = true;
        shieldRenderer.positionCount = segmentCount;
        shieldRenderer.startWidth = lineWidth;
        shieldRenderer.endWidth = lineWidth;
        shieldRenderer.startColor = shieldColor;
        shieldRenderer.endColor = shieldColor;
        shieldRenderer.sortingOrder = sortingOrder;
        for (int index = 0; index < segmentCount; index++)
        {
            float angle = index * Mathf.PI * 2f / segmentCount;
            shieldRenderer.SetPosition(index, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius));
        }
    }

    private void SetVisible(bool value)
    {
        if (shieldRenderer != null)
        {
            shieldRenderer.enabled = value;
        }
    }
}
