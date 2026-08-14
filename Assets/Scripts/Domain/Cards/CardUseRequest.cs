/*
 * 描述一次与 Unity 输入和具体效果无关的用牌请求。
 */
using System;

namespace LastPosition.Domain.Cards
{
    public readonly struct CardUseRequest
    {
        public CardUseRequest(string cardId, float directionX, float directionY)
        {
            if (string.IsNullOrWhiteSpace(cardId))
            {
                throw new ArgumentException("卡牌 ID 不能为空。", nameof(cardId));
            }

            if (!IsFinite(directionX) || !IsFinite(directionY))
            {
                throw new ArgumentOutOfRangeException(nameof(directionX), "方向必须是有限数值。");
            }

            CardId = cardId;
            DirectionX = directionX;
            DirectionY = directionY;
        }

        public string CardId { get; }
        public float DirectionX { get; }
        public float DirectionY { get; }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
