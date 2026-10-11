namespace SafeGG.ViewModels
{
    public class PublicUserProfileViewModel
    {
        public long UserId { get; set; }

        public string Nickname { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; }

        public string MerchantGradeName { get; set; } = "일반 상인";

        public int TrustScore { get; set; }

        public string UserStatus { get; set; } = string.Empty;

        public DateTime JoinedAt { get; set; }


        // 거래 통계
        public int CompletedTradeCount { get; set; }

        public int CompletedSalesCount { get; set; }

        public int CompletedPurchaseCount { get; set; }

        public int CancelledTradeCount { get; set; }

        public int RecommendationCount { get; set; }


        // 인증 현황
        public bool IsEmailVerified { get; set; }

        public bool IsPhoneVerified { get; set; }


        // 후기 통계
        public int ReviewCount { get; set; }

        public double AverageRating { get; set; }


        public List<PublicTradeHistoryItemViewModel> RecentTrades { get; set; }
            = new();

        public List<PublicReviewItemViewModel> RecentReviews { get; set; }
            = new();
    }


    public class PublicTradeHistoryItemViewModel
    {
        public long TradeId { get; set; }

        public string ItemName { get; set; } = string.Empty;

        public string GameName { get; set; } = "-";

        public string Role { get; set; } = string.Empty;

        public string TradeType { get; set; } = string.Empty;

        public long TradeAmount { get; set; }

        public DateTime CompletedAt { get; set; }
    }


    public class PublicReviewItemViewModel
    {
        public string WriterNickname { get; set; } = string.Empty;

        public byte Rating { get; set; }

        public string? Content { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
