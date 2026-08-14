/*
 * 管理同一批地面印记的唯一选择，并将选中印记写入本局持有集合。
 */
using System;
using System.Collections.Generic;

namespace LastPosition.Domain.Imprints
{
    public sealed class ImprintChoiceSession
    {
        private readonly ImprintCollection collection;
        private readonly CardImprintDefinition[] options;

        public ImprintChoiceSession(ImprintCollection collection, CardImprintDefinition[] options)
        {
            this.collection = collection ?? throw new ArgumentNullException(nameof(collection));
            if (options == null || options.Length == 0)
            {
                throw new ArgumentException("印记选项不能为空。", nameof(options));
            }

            this.options = (CardImprintDefinition[])options.Clone();
            foreach (CardImprintDefinition option in this.options)
            {
                if (option == null)
                {
                    throw new ArgumentException("印记选项不能包含空项。", nameof(options));
                }
            }
        }

        public IReadOnlyList<CardImprintDefinition> Options => options;
        public bool IsResolved { get; private set; }
        public CardImprintDefinition SelectedDefinition { get; private set; }

        public bool TrySelect(string imprintId)
        {
            if (IsResolved || string.IsNullOrWhiteSpace(imprintId))
            {
                return false;
            }

            foreach (CardImprintDefinition option in options)
            {
                if (!string.Equals(option.ImprintId, imprintId, StringComparison.Ordinal))
                {
                    continue;
                }

                if (!collection.TryAdd(option))
                {
                    return false;
                }

                SelectedDefinition = option;
                IsResolved = true;
                return true;
            }

            return false;
        }
    }
}
