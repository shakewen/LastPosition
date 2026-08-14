/*
 * 集中定义当前三张基础牌的稳定请求标识，避免 Runtime 在多处散落字符串字面量。
 */
namespace LastPosition.Domain.Cards
{
    public static class BasicCardIds
    {
        public const string Attack = "attack";
        public const string Dodge = "dodge";
        public const string Heal = "heal";
    }
}
