/*
 * 显示地面印记的透明二选一灰盒面板，并将确认结果交给共享选择批次。
 */
using LastPosition.Domain.Imprints;
using UnityEngine;

public sealed class ImprintChoiceHUD : MonoBehaviour
{
    [Header("玩家印记交互")]
    [SerializeField] private PlayerImprintInteractor playerInteractor;

    private ImprintChoiceDrop choiceDrop;
    private int selectedOptionIndex;

    public bool IsVisible => choiceDrop != null && choiceDrop.Session != null && !choiceDrop.Session.IsResolved;
    public int SelectedOptionIndex => selectedOptionIndex;
    public int OptionCount => IsVisible ? choiceDrop.Session.Options.Count : 0;

    private void Awake()
    {
        if (playerInteractor == null)
        {
            playerInteractor = FindFirstObjectByType<PlayerImprintInteractor>();
        }
    }

    private void OnEnable()
    {
        if (playerInteractor != null)
        {
            playerInteractor.ChoiceOpened += Show;
        }
    }

    private void OnDisable()
    {
        if (playerInteractor != null)
        {
            playerInteractor.ChoiceOpened -= Show;
        }

        UnsubscribeFromChoiceDrop();
        choiceDrop = null;
    }

    private void Update()
    {
        if (!IsVisible)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow))
        {
            MoveSelection(-1);
        }
        else if (Input.GetKeyDown(KeyCode.RightArrow))
        {
            MoveSelection(1);
        }
        else if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
        {
            TryConfirmSelection();
        }
    }

    public bool MoveSelection(int direction)
    {
        if (!IsVisible || direction == 0)
        {
            return false;
        }

        int optionCount = choiceDrop.Session.Options.Count;
        selectedOptionIndex = (selectedOptionIndex + direction % optionCount + optionCount) % optionCount;
        return true;
    }

    public bool TryConfirmSelection()
    {
        if (!IsVisible)
        {
            return false;
        }

        return choiceDrop.TrySelect(choiceDrop.Session.Options[selectedOptionIndex].ImprintId);
    }

    public bool SelectOption(int optionIndex)
    {
        if (!IsVisible || optionIndex < 0 || optionIndex >= choiceDrop.Session.Options.Count)
        {
            return false;
        }

        selectedOptionIndex = optionIndex;
        return true;
    }

    public string GetOptionTitle(int optionIndex)
    {
        CardImprintDefinition definition = GetOption(optionIndex);
        return definition == null ? string.Empty : ImprintChoiceText.GetTitle(definition.ImprintId);
    }

    public string GetOptionDescription(int optionIndex)
    {
        CardImprintDefinition definition = GetOption(optionIndex);
        return definition == null ? string.Empty : ImprintChoiceText.GetDescription(definition);
    }

    public string GetOptionCardLabel(int optionIndex)
    {
        CardImprintDefinition definition = GetOption(optionIndex);
        return definition == null ? string.Empty : ImprintChoiceText.GetCardLabel(definition.CardId);
    }

    private void Show(ImprintChoiceDrop drop)
    {
        UnsubscribeFromChoiceDrop();
        choiceDrop = drop;
        selectedOptionIndex = 0;
        if (choiceDrop != null)
        {
            choiceDrop.ChoiceResolved += HandleChoiceResolved;
        }
    }

    private void HandleChoiceResolved(CardImprintDefinition definition)
    {
        UnsubscribeFromChoiceDrop();
        choiceDrop = null;
    }

    private void UnsubscribeFromChoiceDrop()
    {
        if (choiceDrop != null)
        {
            choiceDrop.ChoiceResolved -= HandleChoiceResolved;
        }
    }

    private CardImprintDefinition GetOption(int optionIndex)
    {
        if (!IsVisible || optionIndex < 0 || optionIndex >= choiceDrop.Session.Options.Count)
        {
            return null;
        }

        return choiceDrop.Session.Options[optionIndex];
    }

}
