/*
 * 定义玩家用牌 Feature 向 Unity 物理与表现请求实际动作的唯一端口。
 */
using LastPosition.Domain.Cards;

namespace LastPosition.Application.Combat
{
    public interface IPlayerCardActionPort
    {
        bool TryExecute(CardUseRequest request);
    }
}
