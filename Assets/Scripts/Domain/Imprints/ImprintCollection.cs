/*
 * 保存本局已获得印记，并统一判断重复、标签和互斥资格。
 */
using System;
using System.Collections.Generic;

namespace LastPosition.Domain.Imprints
{
    public sealed class ImprintCollection
    {
        private readonly List<CardImprintDefinition> definitions = new List<CardImprintDefinition>();
        private readonly HashSet<string> imprintIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<CardTag> tags = new HashSet<CardTag>();
        private readonly HashSet<string> exclusionGroups = new HashSet<string>(StringComparer.Ordinal);

        public IReadOnlyList<CardImprintDefinition> Definitions => definitions;

        public bool TryAdd(CardImprintDefinition definition)
        {
            if (!CanAdd(definition))
            {
                return false;
            }

            definitions.Add(definition);
            imprintIds.Add(definition.ImprintId);
            foreach (CardTag tag in definition.GrantedTags)
            {
                tags.Add(tag);
            }

            if (!string.IsNullOrEmpty(definition.ExclusionGroup))
            {
                exclusionGroups.Add(definition.ExclusionGroup);
            }

            return true;
        }

        public bool CanAdd(CardImprintDefinition definition)
        {
            if (definition == null || imprintIds.Contains(definition.ImprintId))
            {
                return false;
            }

            if (!string.IsNullOrEmpty(definition.ExclusionGroup) && exclusionGroups.Contains(definition.ExclusionGroup))
            {
                return false;
            }

            foreach (CardTag tag in definition.RequiredTags)
            {
                if (!tags.Contains(tag))
                {
                    return false;
                }
            }

            foreach (CardTag tag in definition.BlockedTags)
            {
                if (tags.Contains(tag))
                {
                    return false;
                }
            }

            return true;
        }

        public bool HasTag(CardTag tag)
        {
            return tags.Contains(tag);
        }

        public bool ContainsExclusionGroup(string exclusionGroup)
        {
            return !string.IsNullOrWhiteSpace(exclusionGroup) && exclusionGroups.Contains(exclusionGroup);
        }
    }
}
