/*
 * 为灰盒印记选择提供可替换的中文标题和含参数的短效果描述。
 */
using LastPosition.Domain.Imprints;

internal static class ImprintChoiceText
{
    public static string GetCardLabel(string cardId)
    {
        switch (cardId)
        {
            case "attack": return "攻击牌";
            case "dodge": return "闪避牌";
            case "heal": return "回复牌";
            default: return "基础牌";
        }
    }

    public static string GetTitle(string imprintId)
    {
        switch (imprintId)
        {
            case "AttackFanSector": return "前方扇形";
            case "AttackBurningRage": return "怒火中烧";
            case "AttackOverbearing": return "盛气凌人";
            case "AttackVampire": return "吸血鬼";
            case "DodgeHeartbreakTrail": return "伤心地带";
            case "DodgeDeflectionField": return "偏转力场";
            case "DodgeWindingLeap": return "曲径折跃";
            case "DodgeAceDriver": return "王牌车手";
            case "HealBloodOath": return "歃血";
            case "HealBrutalStrike": return "残虐猛击";
            case "HealElixir": return "仙丹";
            default: return "未知印记";
        }
    }

    public static string GetDescription(CardImprintDefinition definition)
    {
        switch (definition.ImprintId)
        {
            case "AttackFanSector": return $"前方 {GetParameter(definition, "angle"):0}° 扇形切割，穿透 {GetParameter(definition, "penetration"):0} 个目标。";
            case "AttackBurningRage": return $"蓄力 {GetParameter(definition, "chargeMinDuration"):0.0}–{GetParameter(definition, "chargeMaxDuration"):0.0} 秒，满蓄力伤害 ×{GetParameter(definition, "chargedDamageMultiplier"):0.0}。";
            case "AttackOverbearing": return $"连续发射 {GetParameter(definition, "shotCount"):0} 发，每发伤害 ×{GetParameter(definition, "damagePerShotMultiplier"):0.0}。";
            case "AttackVampire": return $"击杀时回复最大生命的 {GetParameter(definition, "healRatio") * 100f:0}%。";
            case "DodgeHeartbreakTrail": return $"闪避后留下 {GetParameter(definition, "trailDuration"):0.0} 秒伤害轨迹。";
            case "DodgeDeflectionField": return $"闪避时获得 {GetParameter(definition, "shieldStacks"):0} 层、持续 {GetParameter(definition, "shieldDuration"):0.0} 秒的护盾。";
            case "DodgeWindingLeap": return $"传送至目标后方 {GetParameter(definition, "behindOffset"):0.0} 米。";
            case "DodgeAceDriver": return $"高速滑行 {GetParameter(definition, "slideDuration"):0.0} 秒，期间可攻击。";
            case "HealBloodOath": return $"下一张攻击伤害 ×{GetParameter(definition, "nextAttackDamageMultiplier"):0.0}。";
            case "HealBrutalStrike": return $"攻击提高至 ×{GetParameter(definition, "tempAttackDamageMultiplier"):0.0}，持续 {GetParameter(definition, "tempAttackBuffDuration"):0.0} 秒。";
            case "HealElixir": return $"最大生命与当前生命 +{GetParameter(definition, "maxHealthBonus"):0}。";
            default: return "获得一项本局强化。";
        }
    }

    private static float GetParameter(CardImprintDefinition definition, string key)
    {
        foreach (ImprintParameter parameter in definition.Parameters)
        {
            if (parameter.Key == key)
            {
                return parameter.Value;
            }
        }

        return 0f;
    }
}
