using System.ComponentModel.DataAnnotations;

namespace SafeGG.ViewModels
{
    public class PointChargeViewModel
    {
        // 현재 사용 가능한 포인트
        public long CurrentPointBalance { get; set; }

        // 충전할 금액
        [Required(ErrorMessage = "충전 금액을 입력해주세요.")]
        [Range(1000, 1000000,
            ErrorMessage = "충전 금액은 1,000원 이상 1,000,000원 이하로 입력해주세요.")]
        public long ChargeAmount { get; set; }
    }
}