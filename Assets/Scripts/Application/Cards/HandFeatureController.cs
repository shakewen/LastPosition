/*
 * 协调手牌领域状态，并向外发布状态变化快照。
 */
using System;
using System.Collections.Generic;
using LastPosition.Domain.Cards;

namespace LastPosition.Application.Cards
{

public sealed class HandFeatureController : IHandCardPort
{
    private readonly HandState handState;

    public HandFeatureController(HandConfiguration configuration, Random random)
    {
        handState = new HandState(configuration, random);
    }

    public event Action<HandSnapshot> Changed;

    public HandSnapshot Snapshot => handState.CreateSnapshot();

    public void Reset()
    {
        handState.Reset();
        PublishChanged();
    }

    public void Tick(float deltaTime)
    {
        int countBeforeTick = handState.Count;
        float progressBeforeTick = handState.DrawProgress01;
        handState.Tick(deltaTime);
        if (countBeforeTick != handState.Count || Math.Abs(progressBeforeTick - handState.DrawProgress01) > float.Epsilon)
        {
            PublishChanged();
        }
    }

    public bool TryUse(string cardId)
    {
        bool wasUsed = handState.TryUse(cardId);
        if (wasUsed)
        {
            PublishChanged();
        }

        return wasUsed;
    }

    public void Restore(IReadOnlyList<string> cardIds)
    {
        handState.Restore(cardIds);
        PublishChanged();
    }

    private void PublishChanged()
    {
        Changed?.Invoke(handState.CreateSnapshot());
    }
}
}
