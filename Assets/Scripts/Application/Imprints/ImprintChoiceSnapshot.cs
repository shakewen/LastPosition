/*
 * 将当前印记选择会话转换为 Presentation 可直接渲染的稳定只读快照。
 */
using System;
using System.Collections.Generic;
using LastPosition.Domain.Imprints;

namespace LastPosition.Application.Imprints
{
    public sealed class ImprintChoiceSnapshot
    {
        private readonly ImprintChoiceOptionSnapshot[] options;

        private ImprintChoiceSnapshot(ImprintChoiceOptionSnapshot[] options, int selectedOptionIndex)
        {
            this.options = options;
            SelectedOptionIndex = selectedOptionIndex;
        }

        public IReadOnlyList<ImprintChoiceOptionSnapshot> Options => options;
        public int SelectedOptionIndex { get; }

        public static ImprintChoiceSnapshot Create(ImprintChoiceSession session, int selectedOptionIndex)
        {
            if (session == null)
            {
                throw new ArgumentNullException(nameof(session));
            }

            var snapshots = new ImprintChoiceOptionSnapshot[session.Options.Count];
            for (int index = 0; index < snapshots.Length; index++)
            {
                CardImprintDefinition option = session.Options[index];
                snapshots[index] = new ImprintChoiceOptionSnapshot(option.ImprintId, option.CardId);
            }

            int selectedIndex = snapshots.Length == 0 ? 0 : Math.Max(0, Math.Min(selectedOptionIndex, snapshots.Length - 1));
            return new ImprintChoiceSnapshot(snapshots, selectedIndex);
        }
    }

    public sealed class ImprintChoiceOptionSnapshot
    {
        public ImprintChoiceOptionSnapshot(string imprintId, string cardId)
        {
            ImprintId = imprintId;
            CardId = cardId;
        }

        public string ImprintId { get; }
        public string CardId { get; }
    }
}
