using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.ViewModels;

namespace SafeGG.Controllers
{
    public class UsersController : Controller
    {
        private readonly SafeGGDbContext _context;

        public UsersController(SafeGGDbContext context)
        {
            _context = context;
        }


        // =====================================================
        // 공개 사용자 프로필
        // 이메일 / 휴대폰 번호 자체는 공개하지 않고
        // 인증 완료 여부만 공개한다.
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Profile(long id)
        {
            var user = await _context.Users
                .Include(u => u.MerchantGrade)
                .FirstOrDefaultAsync(u =>
                    u.UserId == id
                    &&
                    u.WithdrawnAt == null
                );


            if (user == null)
            {
                return NotFound();
            }


            // =================================================
            // 거래 통계
            // =================================================
            var userTrades = _context.Trades
                .Where(t =>
                    t.BuyerId == id
                    ||
                    t.SellerId == id
                );


            int completedTradeCount = await userTrades
                .CountAsync(t =>
                    t.TradeStatus == "Completed"
                );


            int completedSalesCount = await userTrades
                .CountAsync(t =>
                    t.SellerId == id
                    &&
                    t.TradeStatus == "Completed"
                );


            int completedPurchaseCount = await userTrades
                .CountAsync(t =>
                    t.BuyerId == id
                    &&
                    t.TradeStatus == "Completed"
                );


            int cancelledTradeCount = await userTrades
                .CountAsync(t =>
                    t.TradeStatus == "Cancelled"
                );


            // =================================================
            // 최근 완료 거래
            // 진행 중인 거래 상대방 정보는 공개하지 않는다.
            // =================================================
            var recentTradeEntities = await _context.Trades
                .Include(t => t.Item)
                    .ThenInclude(i => i.Game)
                .Where(t =>
                    (t.BuyerId == id || t.SellerId == id)
                    &&
                    t.TradeStatus == "Completed"
                )
                .OrderByDescending(t =>
                    t.CompletedAt ?? t.CreatedAt
                )
                .Take(10)
                .ToListAsync();


            var recentTrades = recentTradeEntities
                .Select(t =>
                    new PublicTradeHistoryItemViewModel
                    {
                        TradeId = t.TradeId,

                        ItemName =
                            t.Item?.ItemName
                            ?? "삭제된 상품",

                        GameName =
                            t.Item?.Game?.GameName
                            ?? "-",

                        Role =
                            t.SellerId == id
                                ? "판매"
                                : "구매",

                        TradeType =
                            t.TradeType,

                        TradeAmount =
                            t.TradeAmount,

                        CompletedAt =
                            t.CompletedAt
                            ?? t.CreatedAt
                    }
                )
                .ToList();


            // =================================================
            // 인증 현황
            // =================================================
            var verifications = await _context.UserVerifications
                .Where(v =>
                    v.UserId == id
                    &&
                    v.IsVerified
                )
                .ToListAsync();


            bool isEmailVerified = verifications
                .Any(v =>
                    string.Equals(
                        v.VerificationType,
                        "Email",
                        StringComparison.OrdinalIgnoreCase
                    )
                );


            bool isPhoneVerified = verifications
                .Any(v =>
                    string.Equals(
                        v.VerificationType,
                        "Phone",
                        StringComparison.OrdinalIgnoreCase
                    )
                    ||
                    string.Equals(
                        v.VerificationType,
                        "Mobile",
                        StringComparison.OrdinalIgnoreCase
                    )
                    ||
                    string.Equals(
                        v.VerificationType,
                        "PhoneNumber",
                        StringComparison.OrdinalIgnoreCase
                    )
                );


            // =================================================
            // 공개 후기
            // =================================================
            var reviewEntities = await _context.Reviews
                .Include(r => r.Writer)
                .Where(r =>
                    r.TargetUserId == id
                    &&
                    r.IsVisible
                )
                .OrderByDescending(r =>
                    r.CreatedAt
                )
                .Take(10)
                .ToListAsync();


            int reviewCount = await _context.Reviews
                .CountAsync(r =>
                    r.TargetUserId == id
                    &&
                    r.IsVisible
                );


            double averageRating = 0;

            if (reviewCount > 0)
            {
                averageRating = await _context.Reviews
                    .Where(r =>
                        r.TargetUserId == id
                        &&
                        r.IsVisible
                    )
                    .AverageAsync(r =>
                        (double)r.Rating
                    );
            }


            var recentReviews = reviewEntities
                .Select(r =>
                    new PublicReviewItemViewModel
                    {
                        WriterNickname =
                            r.Writer?.Nickname
                            ?? "회원",

                        Rating =
                            r.Rating,

                        Content =
                            r.Content,

                        CreatedAt =
                            r.CreatedAt
                    }
                )
                .ToList();


            var model = new PublicUserProfileViewModel
            {
                UserId = user.UserId,

                Nickname = user.Nickname,

                ProfileImageUrl =
                    user.ProfileImageUrl,

                MerchantGradeName =
                    user.MerchantGrade?.GradeName
                    ?? "일반 상인",

                TrustScore =
                    user.TrustScore,

                UserStatus =
                    user.UserStatus,

                JoinedAt =
                    user.CreatedAt,

                CompletedTradeCount =
                    completedTradeCount,

                CompletedSalesCount =
                    completedSalesCount,

                CompletedPurchaseCount =
                    completedPurchaseCount,

                CancelledTradeCount =
                    cancelledTradeCount,

                RecommendationCount = await _context.Reviews
                    .CountAsync(r =>
                        r.TargetUserId == user.UserId &&
                        r.IsRecommended),

                IsEmailVerified =
                    isEmailVerified,

                IsPhoneVerified =
                    isPhoneVerified,

                ReviewCount =
                    reviewCount,

                AverageRating =
                    averageRating,

                RecentTrades =
                    recentTrades,

                RecentReviews =
                    recentReviews
            };


            return View(model);
        }
    }
}
