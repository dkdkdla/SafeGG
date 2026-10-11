using System.ComponentModel.DataAnnotations;

namespace SafeGG.ViewModels
{
    public class PasswordConfirmViewModel
    {
        [Required(ErrorMessage = "비밀번호를 입력해주세요.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}