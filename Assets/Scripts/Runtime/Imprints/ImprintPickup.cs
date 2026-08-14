/*
 * 代表一个可交互的地面印记实体，并把交互请求转交给同批的二选一结算。
 */
using LastPosition.Domain.Imprints;
using UnityEngine;

public sealed class ImprintPickup : MonoBehaviour
{
    [Header("共享印记选择批次")]
    [SerializeField] private ImprintChoiceDrop choiceDrop;

    private PlayerImprintInteractor nearbyInteractor;

    public ImprintChoiceDrop ChoiceDrop => choiceDrop;

    public bool TryInteract(ImprintCollection collection)
    {
        if (choiceDrop == null)
        {
            return false;
        }

        choiceDrop.RegisterPickup(this);
        return choiceDrop.TryOpenChoice(collection);
    }

    public void SetChoiceDrop(ImprintChoiceDrop value)
    {
        if (choiceDrop != null)
        {
            choiceDrop.UnregisterPickup(this);
        }

        choiceDrop = value;
        RegisterWithChoiceDrop();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerImprintInteractor interactor = other.GetComponentInParent<PlayerImprintInteractor>();
        if (interactor == null)
        {
            return;
        }

        nearbyInteractor = interactor;
        interactor.RegisterNearbyPickup(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        PlayerImprintInteractor interactor = other.GetComponentInParent<PlayerImprintInteractor>();
        if (interactor == null || interactor != nearbyInteractor)
        {
            return;
        }

        interactor.UnregisterNearbyPickup(this);
        nearbyInteractor = null;
    }

    private void OnEnable()
    {
        RegisterWithChoiceDrop();
    }

    private void OnDisable()
    {
        if (nearbyInteractor != null)
        {
            nearbyInteractor.UnregisterNearbyPickup(this);
            nearbyInteractor = null;
        }

        if (choiceDrop != null)
        {
            choiceDrop.UnregisterPickup(this);
        }
    }

    internal void Hide()
    {
        gameObject.SetActive(false);
    }

    private void RegisterWithChoiceDrop()
    {
        if (choiceDrop != null)
        {
            choiceDrop.RegisterPickup(this);
        }
    }
}
