/*
 * 定义正式印记选择界面的最小渲染契约，不绑定具体 Canvas、Prefab 或输入实现。
 */
using LastPosition.Application.Imprints;

namespace LastPosition.Presentation.Imprints
{
    public interface IImprintChoiceView
    {
        void Render(ImprintChoiceSnapshot snapshot);
        void Hide();
    }
}
