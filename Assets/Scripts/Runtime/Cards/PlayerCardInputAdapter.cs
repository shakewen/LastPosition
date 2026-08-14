/*
 * 将已采集的基础按键状态和方向转换为按原顺序排列的用牌请求。
 */
using System.Collections.Generic;
using LastPosition.Domain.Cards;
using UnityEngine;

public sealed class PlayerCardInputAdapter
{
    private static readonly CardUseRequest[] NoRequests = new CardUseRequest[0];
    private readonly string attackCardId;
    private readonly string dodgeCardId;
    private readonly string healCardId;

    public PlayerCardInputAdapter()
        : this(BasicCardIds.Attack, BasicCardIds.Dodge, BasicCardIds.Heal)
    {
    }

    public PlayerCardInputAdapter(string attackCardId, string dodgeCardId, string healCardId)
    {
        this.attackCardId = RequireCardId(attackCardId, nameof(attackCardId));
        this.dodgeCardId = RequireCardId(dodgeCardId, nameof(dodgeCardId));
        this.healCardId = RequireCardId(healCardId, nameof(healCardId));
    }

    public IReadOnlyList<CardUseRequest> Collect(
        bool attackPressed,
        bool dodgePressed,
        bool healPressed,
        Vector2 attackDirection,
        Vector2 dodgeDirection)
    {
        if (!attackPressed && !dodgePressed && !healPressed)
        {
            return NoRequests;
        }

        var requests = new List<CardUseRequest>(3);
        if (attackPressed)
        {
            requests.Add(new CardUseRequest(attackCardId, attackDirection.x, attackDirection.y));
        }

        if (dodgePressed)
        {
            requests.Add(new CardUseRequest(dodgeCardId, dodgeDirection.x, dodgeDirection.y));
        }

        if (healPressed)
        {
            requests.Add(new CardUseRequest(healCardId, 0f, 0f));
        }

        return requests;
    }

    private static string RequireCardId(string cardId, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(cardId))
        {
            throw new System.ArgumentException("卡牌 ID 不能为空。", parameterName);
        }

        return cardId;
    }
}
