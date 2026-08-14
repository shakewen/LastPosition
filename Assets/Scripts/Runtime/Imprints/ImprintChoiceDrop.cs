/*
 * 保存同批地面印记的二选一会话，向交互和未来 UI 发布打开与结算结果。
 */
using System;
using System.Collections.Generic;
using LastPosition.Domain.Imprints;
using UnityEngine;

public sealed class ImprintChoiceDrop : MonoBehaviour
{
    [Header("同批印记选项")]
    [SerializeField] private CardImprintDefinitionAsset[] options = Array.Empty<CardImprintDefinitionAsset>();

    private readonly List<ImprintPickup> pickups = new List<ImprintPickup>();
    private ImprintChoiceSession session;

    public event Action<ImprintChoiceSession> ChoiceOpened;
    public event Action<CardImprintDefinition> ChoiceResolved;

    public ImprintChoiceSession Session => session;

    public bool ConfigureOptions(CardImprintDefinitionAsset[] configuredOptions)
    {
        if (session != null || configuredOptions == null || configuredOptions.Length == 0 || configuredOptions.Length > 2)
        {
            return false;
        }

        for (int index = 0; index < configuredOptions.Length; index++)
        {
            if (configuredOptions[index] == null)
            {
                return false;
            }
        }

        options = (CardImprintDefinitionAsset[])configuredOptions.Clone();
        return true;
    }

    public bool TryOpenChoice(ImprintCollection collection)
    {
        if (session != null || collection == null || !TryCreateDefinitions(out CardImprintDefinition[] definitions))
        {
            return false;
        }

        session = new ImprintChoiceSession(collection, definitions);
        ChoiceOpened?.Invoke(session);
        return true;
    }

    public bool TrySelect(string imprintId)
    {
        if (session == null || !session.TrySelect(imprintId))
        {
            return false;
        }

        ChoiceResolved?.Invoke(session.SelectedDefinition);
        HidePickups();
        return true;
    }

    public void RegisterPickup(ImprintPickup pickup)
    {
        if (pickup != null && !pickups.Contains(pickup))
        {
            pickups.Add(pickup);
        }
    }

    public void UnregisterPickup(ImprintPickup pickup)
    {
        pickups.Remove(pickup);
    }

    private bool TryCreateDefinitions(out CardImprintDefinition[] definitions)
    {
        if (options == null || options.Length == 0 || options.Length > 2)
        {
            definitions = null;
            return false;
        }

        definitions = new CardImprintDefinition[options.Length];
        for (int index = 0; index < options.Length; index++)
        {
            if (options[index] == null)
            {
                definitions = null;
                return false;
            }

            definitions[index] = options[index].CreateDefinition();
        }

        return true;
    }

    private void HidePickups()
    {
        for (int index = pickups.Count - 1; index >= 0; index--)
        {
            ImprintPickup pickup = pickups[index];
            if (pickup == null)
            {
                pickups.RemoveAt(index);
                continue;
            }

            pickup.Hide();
        }
    }
}
