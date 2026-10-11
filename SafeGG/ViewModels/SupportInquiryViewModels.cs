using System.ComponentModel.DataAnnotations;

namespace SafeGG.ViewModels;

public class SupportInquiryCreateViewModel
{
    [Required(ErrorMessage = "문의 유형을 선택해 주세요.")]
    [StringLength(50)]
    [Display(Name = "문의 유형")]
    public string Category { get; set; } = "거래";

    [Required(ErrorMessage = "문의 제목을 입력해 주세요.")]
    [StringLength(200, ErrorMessage = "제목은 200자 이하로 입력해 주세요.")]
    [Display(Name = "제목")]
    public string Title { get; set; } = "";

    [Required(ErrorMessage = "문의 내용을 입력해 주세요.")]
    [StringLength(4000, ErrorMessage = "문의 내용은 4000자 이하로 입력해 주세요.")]
    [Display(Name = "문의 내용")]
    public string Content { get; set; } = "";
}

public class SupportInquiryAnswerViewModel
{
    public long InquiryId { get; set; }

    public string UserNickname { get; set; } = "";
    public string Category { get; set; } = "";
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    [Required(ErrorMessage = "답변 내용을 입력해 주세요.")]
    [StringLength(4000, ErrorMessage = "답변은 4000자 이하로 입력해 주세요.")]
    [Display(Name = "운영진 답변")]
    public string Answer { get; set; } = "";
}
