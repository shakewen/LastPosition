/*
 * 保存纯领域手牌系统的初始数量、上限、补牌间隔与抽牌候选。
 */
using System;
using System.Collections.Generic;

namespace LastPosition.Domain.Cards
{

public sealed class HandConfiguration
{
    public HandConfiguration(int initialHandSize, int handLimit, float drawInterval, IReadOnlyList<HandDrawOption> drawOptions)
    {
        if (drawOptions == null || drawOptions.Count == 0)
        {
            throw new ArgumentException("At least one draw option is required.", nameof(drawOptions));
        }

        InitialHandSize = Math.Max(0, Math.Min(initialHandSize, Math.Max(1, handLimit)));
        HandLimit = Math.Max(1, handLimit);
        DrawInterval = drawInterval > 0f ? drawInterval : 0.1f;
        DrawOptions = CopyPositiveOptions(drawOptions);
        if (DrawOptions.Count == 0)
        {
            throw new ArgumentException("At least one positive draw weight is required.", nameof(drawOptions));
        }
    }

    public int InitialHandSize { get; }
    public int HandLimit { get; }
    public float DrawInterval { get; }
    public IReadOnlyList<HandDrawOption> DrawOptions { get; }

    private static IReadOnlyList<HandDrawOption> CopyPositiveOptions(IReadOnlyList<HandDrawOption> source)
    {
        var options = new List<HandDrawOption>(source.Count);
        for (int index = 0; index < source.Count; index++)
        {
            if (source[index].Weight > 0f)
            {
                options.Add(source[index]);
            }
        }

        return options.AsReadOnly();
    }
}
}
