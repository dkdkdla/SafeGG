using System.ComponentModel.DataAnnotations;

namespace SafeGG.ViewModels;

public class RegisterViewModel
{
    [Required(ErrorMessage = "이메일을 입력해주세요.")]
    [EmailAddress(ErrorMessage = "올바른 이메일 형식을 입력해주세요.")]
    [StringLength(
        100,
        ErrorMessage = "이메일은 100자 이하로 입력해주세요.")]
    [Display(Name = "이메일")]
    public string Email { get; set; } = string.Empty;


    [Required(ErrorMessage = "비밀번호를 입력해주세요.")]
    [StringLength(
        100,
        MinimumLength = 8,
        ErrorMessage = "비밀번호는 8자 이상 입력해주세요.")]
    [RegularExpression(
        @"^(?=.*[A-Za-z])(?=.*\d)(?=.*[^A-Za-z\d])[\x21-\x7E]{8,100}$",
        ErrorMessage = "비밀번호는 영문, 숫자, 특수문자를 각각 1개 이상 포함해야 합니다.")]
    [DataType(DataType.Password)]
    [Display(Name = "비밀번호")]
    public string Password { get; set; } = string.Empty;


    [Required(ErrorMessage = "비밀번호 확인을 입력해주세요.")]
    [DataType(DataType.Password)]
    [Compare(
        nameof(Password),
        ErrorMessage = "비밀번호와 비밀번호 확인이 일치하지 않습니다.")]
    [Display(Name = "비밀번호 확인")]
    public string ConfirmPassword { get; set; } = string.Empty;


    [Required(ErrorMessage = "닉네임을 입력해주세요.")]
    [StringLength(
        10,
        MinimumLength = 2,
        ErrorMessage = "닉네임은 2자 이상 10자 이하로 입력해주세요.")]
    [Display(Name = "닉네임")]
    public string Nickname { get; set; } = string.Empty;


    [Phone(ErrorMessage = "올바른 휴대전화 번호를 입력해주세요.")]
    [StringLength(
        20,
        ErrorMessage = "휴대전화 번호는 20자 이하로 입력해주세요.")]
    [Display(Name = "휴대전화 번호")]
    public string? PhoneNumber { get; set; }


    [Display(Name = "서비스 이용약관 및 개인정보처리방침 동의")]
    public bool AcceptTerms { get; set; }
}
