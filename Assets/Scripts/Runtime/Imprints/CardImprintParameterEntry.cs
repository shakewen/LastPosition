/*
 * 保存印记资产中单个可调效果参数，并转换为领域参数。
 */
using System;
using LastPosition.Domain.Imprints;
using UnityEngine;

[Serializable]
public sealed class CardImprintParameterEntry
{
    [Header("参数键")]
    [SerializeField] private string key;

    [Header("参数值")]
    [SerializeField] private float value;

    public ImprintParameter CreateParameter()
    {
        return new ImprintParameter(key, value);
    }
}
