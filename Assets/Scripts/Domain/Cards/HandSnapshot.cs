/*
 * 提供手牌状态给 Application 与表现层的不可变只读快照。
 */
using System;
using System.Collections.Generic;

namespace LastPosition.Domain.Cards
{

public sealed class HandSnapshot
{
    public HandSnapshot(IReadOnlyList<string> cardIds, int handLimit, float drawProgress01)
    {
        if (cardIds == null)
        {
            throw new ArgumentNullException(nameof(cardIds));
        }

        var copy = new List<string>(cardIds.Count);
        for (int index = 0; index < cardIds.Count; index++)
        {
            copy.Add(cardIds[index]);
        }

        CardIds = copy.AsReadOnly();
        HandLimit = Math.Max(1, handLimit);
        DrawProgress01 = Math.Clamp(drawProgress01, 0f, 1f);
    }

    public IReadOnlyList<string> CardIds { get; }
    public int HandLimit { get; }
    public int Count => CardIds.Count;
    public bool IsAtHandLimit => Count >= HandLimit;
    public float DrawProgress01 { get; }
}
}
