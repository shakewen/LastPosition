/*
 * 作为玩家用牌用例的唯一 Application 所有者，协调手牌与实际动作端口。
 */
using System;
using LastPosition.Application.Cards;
using LastPosition.Domain.Cards;

namespace LastPosition.Application.Combat
{
    public sealed class PlayerCombatFeatureController
    {
        private readonly IHandCardPort hand;
        private readonly IPlayerCardActionPort actionPort;

        public PlayerCombatFeatureController(IHandCardPort hand, IPlayerCardActionPort actionPort)
        {
            this.hand = hand ?? throw new ArgumentNullException(nameof(hand));
            this.actionPort = actionPort ?? throw new ArgumentNullException(nameof(actionPort));
        }

        public event Action<CardUseResult> Resolved;

        public CardUseResult Execute(CardUseRequest request)
        {
            if (!ContainsCard(request.CardId) || !actionPort.TryExecute(request) || !hand.TryUse(request.CardId))
            {
                return Publish(CardUseResult.Rejected(request));
            }

            return Publish(CardUseResult.Accepted(request));
        }

        private bool ContainsCard(string cardId)
        {
            for (int index = 0; index < hand.Snapshot.CardIds.Count; index++)
            {
                if (hand.Snapshot.CardIds[index] == cardId)
                {
                    return true;
                }
            }

            return false;
        }

        private CardUseResult Publish(CardUseResult result)
        {
            Resolved?.Invoke(result);
            return result;
        }
    }
}
