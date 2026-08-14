/*
 * 定义用牌 Feature 所需的最小手牌状态与消耗端口。
 */
using LastPosition.Domain.Cards;

namespace LastPosition.Application.Cards
{
    public interface IHandCardPort
    {
        HandSnapshot Snapshot { get; }
        bool TryUse(string cardId);
    }
}
