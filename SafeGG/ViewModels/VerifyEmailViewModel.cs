using System.ComponentModel.DataAnnotations;

namespace SafeGG.ViewModels
{
    public class VerifyEmailViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "인증번호를 입력해주세요.")]
        [RegularExpression(@"^\d{6}$",
            ErrorMessage = "인증번호는 6자리 숫자로 입력해주세요.")]
        [Display(Name = "인증번호")]
        public string VerificationCode { get; set; } = string.Empty;
    }
}