/*
 * 从战斗奖励印记池抽取一至两项，并生成共享选择批次的地面印记实体。
 */
using System;
using System.Collections.Generic;
using LastPosition.Domain.Imprints;
using UnityEngine;

public sealed class CombatRoomImprintRewardSpawner : MonoBehaviour
{
    [Header("印记 Pickup Prefab")]
    [SerializeField] private ImprintPickup pickupPrefab;

    [Header("战斗奖励印记池")]
    [SerializeField] private CardImprintDefinitionAsset[] definitionPool = Array.Empty<CardImprintDefinitionAsset>();

    [Header("玩家本局印记")]
    [SerializeField] private PlayerImprintCollection playerImprints;

    [Header("奖励落点")]
    [SerializeField] private Transform dropAnchor;

    [Header("双印记间距")]
    [SerializeField, Min(0f)] private float pickupSpacing = 1.5f;

    private readonly ImprintCandidateSelector candidateSelector = new ImprintCandidateSelector();
    private readonly System.Random random = new System.Random();

    public int TrySpawnCombatReward()
    {
        if (pickupPrefab == null || playerImprints == null)
        {
            return 0;
        }

        CardImprintDefinitionAsset[] selected = SelectRewardAssets();
        if (selected.Length == 0)
        {
            return 0;
        }

        GameObject dropObject = new GameObject("ImprintChoiceDrop");
        dropObject.transform.SetParent(transform, false);
        dropObject.transform.position = GetDropPosition();
        ImprintChoiceDrop drop = dropObject.AddComponent<ImprintChoiceDrop>();
        if (!drop.ConfigureOptions(selected))
        {
            Destroy(dropObject);
            return 0;
        }

        for (int index = 0; index < selected.Length; index++)
        {
            ImprintPickup pickup = Instantiate(pickupPrefab, GetPickupPosition(index, selected.Length), Quaternion.identity, transform);
            pickup.name = $"ImprintPickup_{index + 1}";
            pickup.SetChoiceDrop(drop);
        }

        return selected.Length;
    }

    private CardImprintDefinitionAsset[] SelectRewardAssets()
    {
        var assets = new List<CardImprintDefinitionAsset>();
        var definitions = new List<CardImprintDefinition>();
        if (definitionPool != null)
        {
            for (int index = 0; index < definitionPool.Length; index++)
            {
                CardImprintDefinitionAsset asset = definitionPool[index];
                if (asset == null)
                {
                    continue;
                }

                assets.Add(asset);
                definitions.Add(asset.CreateDefinition());
            }
        }

        IReadOnlyList<CardImprintDefinition> selectedDefinitions = candidateSelector.Draw(
            ImprintRewardSource.CombatReward,
            definitions.ToArray(),
            playerImprints.Collection,
            2,
            random);
        var selectedAssets = new CardImprintDefinitionAsset[selectedDefinitions.Count];
        for (int index = 0; index < selectedDefinitions.Count; index++)
        {
            selectedAssets[index] = FindAsset(selectedDefinitions[index], assets);
        }

        return selectedAssets;
    }

    private static CardImprintDefinitionAsset FindAsset(
        CardImprintDefinition definition,
        IReadOnlyList<CardImprintDefinitionAsset> assets)
    {
        for (int index = 0; index < assets.Count; index++)
        {
            if (assets[index].CreateDefinition().ImprintId == definition.ImprintId)
            {
                return assets[index];
            }
        }

        return null;
    }

    private Vector3 GetDropPosition()
    {
        return dropAnchor == null ? transform.position : dropAnchor.position;
    }

    private Vector3 GetPickupPosition(int index, int count)
    {
        float offset = count == 1 ? 0f : (index == 0 ? -0.5f : 0.5f) * pickupSpacing;
        return GetDropPosition() + Vector3.right * offset;
    }
}
