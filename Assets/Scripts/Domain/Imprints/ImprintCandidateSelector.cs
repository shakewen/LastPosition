/*
 * 按奖励来源、兼容性和权重筛选并抽取本局可获得印记。
 */
using System;
using System.Collections.Generic;

namespace LastPosition.Domain.Imprints
{
    public sealed class ImprintCandidateSelector
    {
        public IReadOnlyList<CardImprintDefinition> SelectCandidates(
            ImprintRewardSource rewardSource,
            CardImprintDefinition[] definitions,
            ImprintCollection collection)
        {
            if (collection == null)
            {
                throw new ArgumentNullException(nameof(collection));
            }

            var candidates = new List<CardImprintDefinition>();
            var seenIds = new HashSet<string>(StringComparer.Ordinal);
            if (definitions == null)
            {
                return candidates;
            }

            foreach (CardImprintDefinition definition in definitions)
            {
                if (definition == null || definition.RewardSource != rewardSource || definition.Weight <= 0f)
                {
                    continue;
                }

                if (seenIds.Add(definition.ImprintId) && collection.CanAdd(definition))
                {
                    candidates.Add(definition);
                }
            }

            return candidates;
        }

        public IReadOnlyList<CardImprintDefinition> Draw(
            ImprintRewardSource rewardSource,
            CardImprintDefinition[] definitions,
            ImprintCollection collection,
            int count,
            Random random)
        {
            if (count <= 0)
            {
                return Array.Empty<CardImprintDefinition>();
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var available = new List<CardImprintDefinition>(SelectCandidates(rewardSource, definitions, collection));
            var selected = new List<CardImprintDefinition>(Math.Min(count, available.Count));
            while (available.Count > 0 && selected.Count < count)
            {
                int index = DrawIndex(available, random);
                CardImprintDefinition definition = available[index];
                selected.Add(definition);
                available.RemoveAt(index);
                if (!string.IsNullOrEmpty(definition.ExclusionGroup))
                {
                    available.RemoveAll(candidate => candidate.ExclusionGroup == definition.ExclusionGroup);
                }
            }

            return selected;
        }

        private static int DrawIndex(IReadOnlyList<CardImprintDefinition> candidates, Random random)
        {
            double totalWeight = 0d;
            for (int index = 0; index < candidates.Count; index++)
            {
                totalWeight += candidates[index].Weight;
            }

            double roll = random.NextDouble() * totalWeight;
            for (int index = 0; index < candidates.Count; index++)
            {
                if (roll < candidates[index].Weight)
                {
                    return index;
                }

                roll -= candidates[index].Weight;
            }

            return candidates.Count - 1;
        }
    }
}
