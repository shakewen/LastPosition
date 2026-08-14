/*
 * 将 Unity 卡牌配置映射为纯手牌领域状态，并兼容当前 CardType 调用方。
 */
using System;
using System.Collections.Generic;
using LastPosition.Application.Cards;
using LastPosition.Domain.Cards;
using UnityEngine;

public sealed class HandController : IHandCardPort
{
    private readonly List<CardType> cards = new List<CardType>();
    private readonly Dictionary<string, CardType> cardTypesById = new Dictionary<string, CardType>(StringComparer.Ordinal);
    private readonly Dictionary<CardType, string> cardIdsByType = new Dictionary<CardType, string>();
    private HandFeatureController feature;

    public HandController()
    {
        ApplyDefaultCardMappings();
        SetFeature(CreateFeature(2, 5, 2f, CreateDefaultDrawOptions(), new System.Random()));
    }

    public IReadOnlyList<CardType> Cards => cards;
    public int Count => feature.Snapshot.Count;
    public bool IsAtHandLimit => feature.Snapshot.IsAtHandLimit;
    public float DrawProgress01 => feature.Snapshot.DrawProgress01;
    public HandSnapshot Snapshot => feature.Snapshot;
    public event Action<HandSnapshot> Changed;

    public void Configure(int initialHandSize, int handLimit, float drawInterval, IReadOnlyList<CardDefinition> definitions, System.Random random)
    {
        ApplyDefaultCardMappings();
        var drawOptions = new List<HandDrawOption>();
        if (definitions != null)
        {
            for (int index = 0; index < definitions.Count; index++)
            {
                CardDefinition definition = definitions[index];
                if (definition == null || definition.Weight <= 0f)
                {
                    continue;
                }

                string cardId = ResolveCardId(definition);
                cardTypesById[cardId] = definition.CardType;
                cardIdsByType[definition.CardType] = cardId;
                drawOptions.Add(new HandDrawOption(cardId, definition.Weight));
            }
        }

        if (drawOptions.Count == 0)
        {
            Debug.LogWarning("HandController ignored an all-zero card weight configuration.");
            return;
        }

        SetFeature(CreateFeature(initialHandSize, handLimit, drawInterval, drawOptions, random ?? new System.Random()));
    }

    public void Reset()
    {
        feature.Reset();
    }

    public void Tick(float deltaTime)
    {
        feature.Tick(deltaTime);
    }

    public bool TryUse(CardType cardType)
    {
        return cardIdsByType.TryGetValue(cardType, out string cardId) && TryUse(cardId);
    }

    public bool TryUse(string cardId)
    {
        return feature.TryUse(cardId);
    }

    public void Restore(IReadOnlyList<CardType> cardTypes)
    {
        if (cardTypes == null)
        {
            throw new ArgumentNullException(nameof(cardTypes));
        }

        var cardIds = new List<string>(cardTypes.Count);
        for (int index = 0; index < cardTypes.Count; index++)
        {
            if (!cardIdsByType.TryGetValue(cardTypes[index], out string cardId))
            {
                throw new ArgumentException("Card type has no configured stable ID.", nameof(cardTypes));
            }

            cardIds.Add(cardId);
        }

        feature.Restore(cardIds);
    }

    public void Restore(IReadOnlyList<string> cardIds)
    {
        if (cardIds == null)
        {
            throw new ArgumentNullException(nameof(cardIds));
        }

        for (int index = 0; index < cardIds.Count; index++)
        {
            if (!cardTypesById.ContainsKey(cardIds[index]))
            {
                throw new ArgumentException("Card ID has no configured runtime mapping.", nameof(cardIds));
            }
        }

        feature.Restore(cardIds);
    }

    private void SetFeature(HandFeatureController nextFeature)
    {
        feature = nextFeature;
        feature.Changed += HandleChanged;
        RefreshCards(feature.Snapshot);
    }

    private void HandleChanged(HandSnapshot snapshot)
    {
        RefreshCards(snapshot);
        Changed?.Invoke(snapshot);
    }

    private void RefreshCards(HandSnapshot snapshot)
    {
        cards.Clear();
        for (int index = 0; index < snapshot.CardIds.Count; index++)
        {
            cards.Add(cardTypesById[snapshot.CardIds[index]]);
        }
    }

    private void ApplyDefaultCardMappings()
    {
        cardTypesById.Clear();
        cardIdsByType.Clear();
        AddCardMapping(BasicCardIds.Attack, CardType.Attack);
        AddCardMapping(BasicCardIds.Dodge, CardType.Dodge);
        AddCardMapping(BasicCardIds.Heal, CardType.Heal);
    }

    private void AddCardMapping(string cardId, CardType cardType)
    {
        cardTypesById[cardId] = cardType;
        cardIdsByType[cardType] = cardId;
    }

    private static HandFeatureController CreateFeature(int initialHandSize, int handLimit, float drawInterval, IReadOnlyList<HandDrawOption> drawOptions, System.Random random)
    {
        return new HandFeatureController(new HandConfiguration(initialHandSize, handLimit, drawInterval, drawOptions), random);
    }

    private static IReadOnlyList<HandDrawOption> CreateDefaultDrawOptions()
    {
        return new[]
        {
            new HandDrawOption(BasicCardIds.Attack, 1f),
            new HandDrawOption(BasicCardIds.Dodge, 1f),
            new HandDrawOption(BasicCardIds.Heal, 1f)
        };
    }

    private static string ResolveCardId(CardDefinition definition)
    {
        if (!string.IsNullOrWhiteSpace(definition.CardId))
        {
            return definition.CardId;
        }

        switch (definition.CardType)
        {
            case CardType.Attack:
                return BasicCardIds.Attack;
            case CardType.Dodge:
                return BasicCardIds.Dodge;
            case CardType.Heal:
                return BasicCardIds.Heal;
            default:
                throw new ArgumentOutOfRangeException(nameof(definition));
        }
    }
}
