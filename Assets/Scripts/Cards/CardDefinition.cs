// 引入 Unity 资源基类与 Sprite 类型。
/*
 * 定义一张基础卡牌的可配置数据资产。
 */
using UnityEngine;

// 提供基础卡牌的可配置数据资产。
[CreateAssetMenu(fileName = "CardDefinition", menuName = "Last Position/Cards/Card Definition")]
public sealed class CardDefinition : ScriptableObject
{
    [Header("卡牌 ID")]
    [SerializeField] private string cardId;
    // 配置卡牌基础类型。
    [Header("卡牌类型")]
    [SerializeField] private CardType cardType;
    // 配置开发阶段显示名称。
    [Header("显示名称")]
    [SerializeField] private string displayName;
    // 配置加权发牌权重。
    [Header("发牌权重")]
    [SerializeField] private float weight = 1f;
    // 配置本原型使用的单一数值。
    [Header("效果数值")]
    [SerializeField] private float value = 10f;
    // 预留开发占位图标引用。
    [Header("图标占位")]
    [SerializeField] private Sprite icon;

    // 提供卡牌类型只读访问。
    public string CardId => cardId;
    public CardType CardType => cardType;
    // 提供显示名称只读访问。
    public string DisplayName => displayName;
    // 提供非负权重只读访问。
    public float Weight => weight;
    // 提供卡牌数值只读访问。
    public float Value => value;
    // 提供可选的占位图标只读访问。
    public Sprite Icon => icon;

    // 在 Inspector 修改时约束权重为非负值。
    private void OnValidate()
    {
        // 避免无效的负权重进入发牌计算。
        weight = Mathf.Max(0f, weight);
    }
}
