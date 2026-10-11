using System.ComponentModel.DataAnnotations;

namespace SafeGG.ViewModels
{
    public class EditProfileViewModel
    {
        public long UserId { get; set; }

        // 이메일은 현재 단계에서는 조회만
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "닉네임을 입력해주세요.")]
        [StringLength(10, ErrorMessage = "닉네임은 10자 이하로 입력해주세요.")]
        public string Nickname { get; set; } = string.Empty;

        [StringLength(20, ErrorMessage = "휴대폰번호는 20자 이하로 입력해주세요.")]
        public string? PhoneNumber { get; set; }
    }
}