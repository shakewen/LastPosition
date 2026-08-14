/*
 * 使用最小 IMGUI 绘制印记二选一的灰盒视觉，不参与选择规则。
 */
using UnityEngine;

[RequireComponent(typeof(ImprintChoiceHUD))]
public sealed class ImprintChoiceHUDView : MonoBehaviour
{
    [Header("选择面板")]
    [SerializeField] private ImprintChoiceHUD choiceHud;

    [Header("面板最大宽度")]
    [SerializeField, Min(240f)] private float maxPanelWidth = 760f;

    private void Awake()
    {
        if (choiceHud == null)
        {
            choiceHud = GetComponent<ImprintChoiceHUD>();
        }
    }

    private void OnGUI()
    {
        if (choiceHud == null || !choiceHud.IsVisible)
        {
            return;
        }

        float panelWidth = Mathf.Min(maxPanelWidth, Screen.width - 48f);
        Rect panel = new Rect((Screen.width - panelWidth) * 0.5f, (Screen.height - 300f) * 0.5f, panelWidth, 300f);
        GUI.Box(panel, "脑机印记：选择一项");

        int count = choiceHud.OptionCount;
        float optionWidth = (panel.width - 48f - (count - 1) * 16f) / count;
        for (int index = 0; index < count; index++)
        {
            Rect option = new Rect(panel.x + 24f + index * (optionWidth + 16f), panel.y + 48f, optionWidth, 220f);
            if (GUI.Button(option, GetOptionLabel(index)))
            {
                choiceHud.SelectOption(index);
                choiceHud.TryConfirmSelection();
            }
        }
    }

    private string GetOptionLabel(int optionIndex)
    {
        string selected = optionIndex == choiceHud.SelectedOptionIndex ? "← 已选择 →" : string.Empty;
        return $"{choiceHud.GetOptionCardLabel(optionIndex)}\n\n{choiceHud.GetOptionTitle(optionIndex)}\n\n{choiceHud.GetOptionDescription(optionIndex)}\n\n{selected}";
    }
}
