namespace SafeGG.ViewModels
{
    public class PointHistoryViewModel
    {
        // 현재 사용 가능한 포인트
        public long AvailablePointBalance { get; set; }

        // 현재 동결된 포인트
        public long FrozenPointBalance { get; set; }

        // 포인트 변동 내역
        public List<PointHistoryItemViewModel> Transactions { get; set; }
            = new List<PointHistoryItemViewModel>();
    }

    public class PointHistoryItemViewModel
    {
        // 충전, 사용, 동결, 반환 등
        public string TransactionType { get; set; } = string.Empty;

        // 사용 가능 포인트 증감
        public long AvailablePointChange { get; set; }

        // 동결 포인트 증감
        public long FrozenPointChange { get; set; }

        // 처리 후 사용 가능 포인트
        public long AvailableBalanceAfter { get; set; }

        // 처리 후 동결 포인트
        public long FrozenBalanceAfter { get; set; }

        // 내용
        public string? Description { get; set; }

        // 처리 일시
        public DateTime CreatedAt { get; set; }
    }
}