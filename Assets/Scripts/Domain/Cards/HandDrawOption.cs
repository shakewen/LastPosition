/*
 * 表示一张可被手牌系统按权重抽取的稳定卡牌 ID。
 */
using System;

namespace LastPosition.Domain.Cards
{

public readonly struct HandDrawOption
{
    public HandDrawOption(string cardId, float weight)
    {
        if (string.IsNullOrWhiteSpace(cardId))
        {
            throw new ArgumentException("Card ID cannot be empty.", nameof(cardId));
        }

        CardId = cardId;
        Weight = Math.Max(0f, weight);
    }

    public string CardId { get; }
    public float Weight { get; }
}
}
