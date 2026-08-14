/*
 * 将印记选择快照交给已注入的正式 View，不参与选择规则、输入或 Unity 场景查找。
 */
using System;
using LastPosition.Application.Imprints;

namespace LastPosition.Presentation.Imprints
{
    public sealed class ImprintChoicePresenter
    {
        private readonly IImprintChoiceView view;

        public ImprintChoicePresenter(IImprintChoiceView view)
        {
            this.view = view ?? throw new ArgumentNullException(nameof(view));
        }

        public void Present(ImprintChoiceSnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            view.Render(snapshot);
        }

        public void Hide()
        {
            view.Hide();
        }
    }
}
