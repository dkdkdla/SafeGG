namespace SafeGG.ViewModels
{
    public class MyPageViewModel
    {
        // 회원 기본 정보
        public long UserId { get; set; }

        public string Nickname { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string? PhoneNumber { get; set; }


        // 상인 등급 / 신뢰도
        public string MerchantGradeName { get; set; } = "등급 없음";

        public int TrustScore { get; set; }


        // 포인트
        public long AvailablePointBalance { get; set; }

        public long FrozenPointBalance { get; set; }


        // 거래 현황
        public int InProgressTradeCount { get; set; }

        public int CompletedTradeCount { get; set; }

        public int CancelledTradeCount { get; set; }


        // 인증 현황
        public bool IsEmailVerified { get; set; }

        public bool IsPhoneVerified { get; set; }


        // 판매대금
        // 실제 정산 기능 구현 전까지 0원으로 사용
        public long AvailableSettlementAmount { get; set; }

        public long PendingSettlementAmount { get; set; }
    }
}