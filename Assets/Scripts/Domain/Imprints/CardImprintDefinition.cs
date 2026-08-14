/*
 * 定义单项脑机印记的候选资格、标签和可配置数值。
 */
using System;
using System.Collections.Generic;

namespace LastPosition.Domain.Imprints
{
    public sealed class CardImprintDefinition
    {
        private readonly CardTag[] grantedTags;
        private readonly CardTag[] requiredTags;
        private readonly CardTag[] blockedTags;
        private readonly ImprintParameter[] parameters;

        public CardImprintDefinition(
            string imprintId,
            string cardId,
            ImprintRewardSource rewardSource,
            float weight,
            CardTag[] grantedTags,
            CardTag[] requiredTags,
            CardTag[] blockedTags,
            string exclusionGroup,
            ImprintParameter[] parameters)
        {
            if (string.IsNullOrWhiteSpace(imprintId))
            {
                throw new ArgumentException("印记 ID 不能为空。", nameof(imprintId));
            }

            if (string.IsNullOrWhiteSpace(cardId))
            {
                throw new ArgumentException("目标卡牌 ID 不能为空。", nameof(cardId));
            }

            if (float.IsNaN(weight) || float.IsInfinity(weight) || weight < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(weight));
            }

            ImprintId = imprintId;
            CardId = cardId;
            RewardSource = rewardSource;
            Weight = weight;
            this.grantedTags = Copy(grantedTags);
            this.requiredTags = Copy(requiredTags);
            this.blockedTags = Copy(blockedTags);
            ExclusionGroup = string.IsNullOrWhiteSpace(exclusionGroup) ? null : exclusionGroup;
            this.parameters = Copy(parameters);
        }

        public string ImprintId { get; }
        public string CardId { get; }
        public ImprintRewardSource RewardSource { get; }
        public float Weight { get; }
        public IReadOnlyList<CardTag> GrantedTags => grantedTags;
        public IReadOnlyList<CardTag> RequiredTags => requiredTags;
        public IReadOnlyList<CardTag> BlockedTags => blockedTags;
        public string ExclusionGroup { get; }
        public IReadOnlyList<ImprintParameter> Parameters => parameters;

        private static T[] Copy<T>(T[] values)
        {
            return values == null ? Array.Empty<T>() : (T[])values.Clone();
        }
    }
}
