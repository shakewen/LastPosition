/*
 * 将用牌请求路由到具体战斗动作，并以统一结果返回是否被接受。
 */
using System;
using LastPosition.Domain.Cards;
using UnityEngine;

public sealed class PlayerCardExecutor
{
    private readonly Func<Vector2, bool> tryUseAttack;
    private readonly Func<Vector2, bool> tryUseDodge;
    private readonly Func<bool> tryUseHeal;
    private readonly string attackCardId;
    private readonly string dodgeCardId;
    private readonly string healCardId;

    public PlayerCardExecutor(
        Func<Vector2, bool> tryUseAttack,
        Func<Vector2, bool> tryUseDodge,
        Func<bool> tryUseHeal)
        : this(BasicCardIds.Attack, BasicCardIds.Dodge, BasicCardIds.Heal, tryUseAttack, tryUseDodge, tryUseHeal)
    {
    }

    public PlayerCardExecutor(
        string attackCardId,
        string dodgeCardId,
        string healCardId,
        Func<Vector2, bool> tryUseAttack,
        Func<Vector2, bool> tryUseDodge,
        Func<bool> tryUseHeal)
    {
        this.attackCardId = RequireCardId(attackCardId, nameof(attackCardId));
        this.dodgeCardId = RequireCardId(dodgeCardId, nameof(dodgeCardId));
        this.healCardId = RequireCardId(healCardId, nameof(healCardId));
        this.tryUseAttack = tryUseAttack ?? throw new ArgumentNullException(nameof(tryUseAttack));
        this.tryUseDodge = tryUseDodge ?? throw new ArgumentNullException(nameof(tryUseDodge));
        this.tryUseHeal = tryUseHeal ?? throw new ArgumentNullException(nameof(tryUseHeal));
    }

    public CardUseResult Execute(CardUseRequest request)
    {
        Vector2 direction = new Vector2(request.DirectionX, request.DirectionY);
        bool accepted = request.CardId switch
        {
            var cardId when cardId == attackCardId => tryUseAttack(direction),
            var cardId when cardId == dodgeCardId => tryUseDodge(direction),
            var cardId when cardId == healCardId => tryUseHeal(),
            _ => false
        };

        return accepted ? CardUseResult.Accepted(request) : CardUseResult.Rejected(request);
    }

    private static string RequireCardId(string cardId, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(cardId))
        {
            throw new ArgumentException("卡牌 ID 不能为空。", parameterName);
        }

        return cardId;
    }
}
