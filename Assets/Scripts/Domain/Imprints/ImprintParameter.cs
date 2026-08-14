/*
 * 保存单个印记可配置数值的稳定键和值。
 */
using System;

namespace LastPosition.Domain.Imprints
{
    public readonly struct ImprintParameter
    {
        public ImprintParameter(string key, float value)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("印记参数键不能为空。", nameof(key));
            }

            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            Key = key;
            Value = value;
        }

        public string Key { get; }
        public float Value { get; }
    }
}
