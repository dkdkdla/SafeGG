using System.ComponentModel.DataAnnotations;

namespace SafeGG.ViewModels
{
    public class ChangePasswordViewModel
    {
        // 현재 비밀번호
        [Required(ErrorMessage = "현재 비밀번호를 입력해주세요.")]
        [DataType(DataType.Password)]
        public string CurrentPassword { get; set; } = string.Empty;


        // 새 비밀번호
        [Required(ErrorMessage = "새 비밀번호를 입력해주세요.")]
        [DataType(DataType.Password)]
        public string NewPassword { get; set; } = string.Empty;


        // 새 비밀번호 확인
        [Required(ErrorMessage = "새 비밀번호를 다시 입력해주세요.")]
        [DataType(DataType.Password)]
        [Compare(
            nameof(NewPassword),
            ErrorMessage = "새 비밀번호가 일치하지 않습니다.")]
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }
}