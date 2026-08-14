/*
 * 将 Inspector 中的印记配置转换为不依赖 Unity 的领域定义。
 */
using System;
using System.Collections.Generic;
using LastPosition.Domain.Imprints;
using UnityEngine;

[CreateAssetMenu(menuName = "LastPosition/Imprints/Card Imprint Definition", fileName = "CardImprintDefinition")]
public sealed class CardImprintDefinitionAsset : ScriptableObject
{
    [Header("印记 ID")]
    [SerializeField] private string imprintId;

    [Header("目标卡牌 ID")]
    [SerializeField] private string cardId;

    [Header("显示文本 ID")]
    [SerializeField] private string displayTextId;

    [Header("档案文本 ID")]
    [SerializeField] private string archiveTextId;

    [Header("奖励来源")]
    [SerializeField] private ImprintRewardSource rewardSource;

    [Header("基础权重")]
    [SerializeField, Min(0f)] private float weight = 1f;

    [Header("已授予 Tag")]
    [SerializeField] private string[] grantedTagValues = Array.Empty<string>();

    [Header("所需 Tag")]
    [SerializeField] private string[] requiredTagValues = Array.Empty<string>();

    [Header("阻塞 Tag")]
    [SerializeField] private string[] blockedTagValues = Array.Empty<string>();

    [Header("互斥组")]
    [SerializeField] private string exclusionGroup;

    [Header("效果数值")]
    [SerializeField] private CardImprintParameterEntry[] parameters = Array.Empty<CardImprintParameterEntry>();

    public string DisplayTextId => displayTextId;
    public string ArchiveTextId => archiveTextId;

    public CardImprintDefinition CreateDefinition()
    {
        return new CardImprintDefinition(
            imprintId,
            cardId,
            rewardSource,
            weight,
            CreateTags(grantedTagValues),
            CreateTags(requiredTagValues),
            CreateTags(blockedTagValues),
            exclusionGroup,
            CreateParameters());
    }

    private ImprintParameter[] CreateParameters()
    {
        if (parameters == null || parameters.Length == 0)
        {
            return Array.Empty<ImprintParameter>();
        }

        var result = new ImprintParameter[parameters.Length];
        for (int index = 0; index < parameters.Length; index++)
        {
            if (parameters[index] == null)
            {
                throw new InvalidOperationException("印记参数不能为空。");
            }

            result[index] = parameters[index].CreateParameter();
        }

        return result;
    }

    private static CardTag[] CreateTags(string[] values)
    {
        if (values == null || values.Length == 0)
        {
            return Array.Empty<CardTag>();
        }

        var tags = new List<CardTag>(values.Length);
        foreach (string value in values)
        {
            tags.Add(new CardTag(value));
        }

        return tags.ToArray();
    }
}
