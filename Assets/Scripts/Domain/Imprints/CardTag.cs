/*
 * 表示用于印记兼容性与效果结算的稳定卡牌标签。
 */
using System;

namespace LastPosition.Domain.Imprints
{
    public readonly struct CardTag : IEquatable<CardTag>
    {
        public CardTag(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("卡牌标签不能为空。", nameof(value));
            }

            Value = value;
        }

        public string Value { get; }

        public bool Equals(CardTag other)
        {
            return string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return obj is CardTag other && Equals(other);
        }

        public override int GetHashCode()
        {
            return Value == null ? 0 : StringComparer.Ordinal.GetHashCode(Value);
        }

        public override string ToString()
        {
            return Value;
        }
    }
}
