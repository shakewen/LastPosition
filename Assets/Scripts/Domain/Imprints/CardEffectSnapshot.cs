/*
 * 表示一张基础牌叠加当前局印记后得到的只读效果快照。
 */
using System;
using System.Collections.Generic;

namespace LastPosition.Domain.Imprints
{
    public sealed class CardEffectSnapshot
    {
        private readonly CardTag[] tags;
        private readonly Dictionary<string, float> parameters;

        public CardEffectSnapshot(string cardId, float baseValue, CardTag[] tags, Dictionary<string, float> parameters)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                throw new ArgumentException("卡牌 ID 不能为空。", nameof(cardId));
            }

            if (float.IsNaN(baseValue) || float.IsInfinity(baseValue))
            {
                throw new ArgumentOutOfRangeException(nameof(baseValue));
            }

            CardId = cardId;
            BaseValue = baseValue;
            FinalValue = baseValue;
            this.tags = tags == null ? Array.Empty<CardTag>() : (CardTag[])tags.Clone();
            this.parameters = parameters == null
                ? new Dictionary<string, float>(StringComparer.Ordinal)
                : new Dictionary<string, float>(parameters, StringComparer.Ordinal);
        }

        public string CardId { get; }
        public float BaseValue { get; }
        public float FinalValue { get; }
        public IReadOnlyList<CardTag> Tags => tags;

        public float GetParameter(string key)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return 0f;
            }

            return parameters.TryGetValue(key, out float value) ? value : 0f;
        }
    }
}
