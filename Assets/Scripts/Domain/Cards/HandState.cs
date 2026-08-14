/*
 * 管理局内手牌的抽取、补牌计时和单张消耗纯规则。
 */
using System;
using System.Collections.Generic;

namespace LastPosition.Domain.Cards
{

public sealed class HandState
{
    private readonly HandConfiguration configuration;
    private readonly Random random;
    private readonly List<string> cardIds = new();
    private float drawElapsed;

    public HandState(HandConfiguration configuration, Random random)
    {
        this.configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        this.random = random ?? throw new ArgumentNullException(nameof(random));
    }

    public IReadOnlyList<string> CardIds => cardIds;
    public int Count => cardIds.Count;
    public bool IsAtHandLimit => Count >= configuration.HandLimit;
    public float DrawProgress01 => IsAtHandLimit ? 0f : Math.Min(1f, drawElapsed / configuration.DrawInterval);

    public void Reset()
    {
        cardIds.Clear();
        drawElapsed = 0f;
        for (int index = 0; index < configuration.InitialHandSize; index++)
        {
            DrawCard();
        }
    }

    public void Tick(float deltaTime)
    {
        if (deltaTime <= 0f || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || IsAtHandLimit)
        {
            return;
        }

        drawElapsed += deltaTime;
        while (drawElapsed >= configuration.DrawInterval && !IsAtHandLimit)
        {
            drawElapsed -= configuration.DrawInterval;
            DrawCard();
        }
    }

    public bool TryUse(string cardId)
    {
        if (string.IsNullOrWhiteSpace(cardId))
        {
            return false;
        }

        int index = cardIds.IndexOf(cardId);
        if (index < 0)
        {
            return false;
        }

        cardIds.RemoveAt(index);
        return true;
    }

    public void Restore(IReadOnlyList<string> restoredCardIds)
    {
        if (restoredCardIds == null)
        {
            throw new ArgumentNullException(nameof(restoredCardIds));
        }

        if (restoredCardIds.Count > configuration.HandLimit)
        {
            throw new ArgumentException("Restored cards exceed the hand limit.", nameof(restoredCardIds));
        }

        cardIds.Clear();
        for (int index = 0; index < restoredCardIds.Count; index++)
        {
            if (string.IsNullOrWhiteSpace(restoredCardIds[index]))
            {
                throw new ArgumentException("Restored card IDs cannot be empty.", nameof(restoredCardIds));
            }

            cardIds.Add(restoredCardIds[index]);
        }

        drawElapsed = 0f;
    }

    public HandSnapshot CreateSnapshot()
    {
        return new HandSnapshot(cardIds, configuration.HandLimit, DrawProgress01);
    }

    private void DrawCard()
    {
        if (IsAtHandLimit)
        {
            return;
        }

        float totalWeight = 0f;
        for (int index = 0; index < configuration.DrawOptions.Count; index++)
        {
            totalWeight += configuration.DrawOptions[index].Weight;
        }

        double roll = random.NextDouble() * totalWeight;
        for (int index = 0; index < configuration.DrawOptions.Count; index++)
        {
            HandDrawOption option = configuration.DrawOptions[index];
            if (roll < option.Weight)
            {
                cardIds.Add(option.CardId);
                return;
            }

            roll -= option.Weight;
        }

        cardIds.Add(configuration.DrawOptions[^1].CardId);
    }
}
}
