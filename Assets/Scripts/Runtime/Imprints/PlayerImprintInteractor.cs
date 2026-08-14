/*
 * 将玩家的 F 键交互请求转交给当前接触范围内的地面印记。
 */
using UnityEngine;

public sealed class PlayerImprintInteractor : MonoBehaviour
{
    private PlayerImprintCollection playerImprints;
    private ImprintPickup nearbyPickup;
    private ImprintChoiceDrop openedChoiceDrop;

    public event System.Action<ImprintChoiceDrop> ChoiceOpened;

    public bool IsChoiceOpen { get; private set; }
    public bool HasNearbyPickup => nearbyPickup != null && !IsChoiceOpen;
    public Transform NearbyPickupTransform => HasNearbyPickup ? nearbyPickup.transform : null;

    private void Awake()
    {
        playerImprints = GetComponent<PlayerImprintCollection>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F))
        {
            TryInteractNearby();
        }
    }

    public void RegisterNearbyPickup(ImprintPickup pickup)
    {
        nearbyPickup = pickup;
    }

    public void UnregisterNearbyPickup(ImprintPickup pickup)
    {
        if (nearbyPickup == pickup)
        {
            nearbyPickup = null;
        }
    }

    public bool TryInteractNearby()
    {
        if (IsChoiceOpen || playerImprints == null || nearbyPickup == null)
        {
            return false;
        }

        ImprintChoiceDrop choiceDrop = nearbyPickup.ChoiceDrop;
        if (choiceDrop == null || !nearbyPickup.TryInteract(playerImprints.Collection))
        {
            return false;
        }

        openedChoiceDrop = choiceDrop;
        openedChoiceDrop.ChoiceResolved += HandleChoiceResolved;
        IsChoiceOpen = true;
        ChoiceOpened?.Invoke(choiceDrop);
        return true;
    }

    private void OnDisable()
    {
        if (openedChoiceDrop != null)
        {
            openedChoiceDrop.ChoiceResolved -= HandleChoiceResolved;
            openedChoiceDrop = null;
        }

        IsChoiceOpen = false;
    }

    private void HandleChoiceResolved(LastPosition.Domain.Imprints.CardImprintDefinition definition)
    {
        if (openedChoiceDrop != null)
        {
            openedChoiceDrop.ChoiceResolved -= HandleChoiceResolved;
            openedChoiceDrop = null;
        }

        IsChoiceOpen = false;
    }
}
