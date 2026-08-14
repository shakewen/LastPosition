/*
 * 表达用牌请求是否已被接受，供 Runtime 和 HUD 在不共享实现细节时传递事实。
 */
namespace LastPosition.Domain.Cards
{
    public readonly struct CardUseResult
    {
        private CardUseResult(CardUseRequest request, bool isAccepted)
        {
            Request = request;
            IsAccepted = isAccepted;
        }

        public CardUseRequest Request { get; }
        public bool IsAccepted { get; }

        public static CardUseResult Accepted(CardUseRequest request)
        {
            return new CardUseResult(request, true);
        }

        public static CardUseResult Rejected(CardUseRequest request)
        {
            return new CardUseResult(request, false);
        }
    }
}
