/*
 * 将基础卡牌面板和本局已获印记解析为独立效果快照。
 */
using System;
using System.Collections.Generic;

namespace LastPosition.Domain.Imprints
{
    public sealed class CardEffectResolver
    {
        public CardEffectSnapshot Resolve(string cardId, float baseValue, ImprintCollection collection)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                throw new ArgumentException("卡牌 ID 不能为空。", nameof(cardId));
            }

            if (float.IsNaN(baseValue) || float.IsInfinity(baseValue))
            {
                throw new ArgumentOutOfRangeException(nameof(baseValue));
            }

            if (collection == null)
            {
                throw new ArgumentNullException(nameof(collection));
            }

            var tags = new HashSet<CardTag>();
            var parameters = new Dictionary<string, float>(StringComparer.Ordinal);
            foreach (CardImprintDefinition definition in collection.Definitions)
            {
                if (!string.Equals(definition.CardId, cardId, StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (CardTag tag in definition.GrantedTags)
                {
                    tags.Add(tag);
                }

                foreach (ImprintParameter parameter in definition.Parameters)
                {
                    parameters[parameter.Key] = parameter.Value;
                }
            }

            return new CardEffectSnapshot(cardId, baseValue, Copy(tags), parameters);
        }

        private static CardTag[] Copy(HashSet<CardTag> tags)
        {
            var result = new CardTag[tags.Count];
            tags.CopyTo(result);
            return result;
        }
    }
}
