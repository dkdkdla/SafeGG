using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

[Index(nameof(UserId), nameof(CreatedAt), Name = "IX_SupportInquiries_UserId_CreatedAt")]
[Index(nameof(Status), nameof(CreatedAt), Name = "IX_SupportInquiries_Status_CreatedAt")]
public class SupportInquiry
{
    [Key]
    public long InquiryId { get; set; }

    public long UserId { get; set; }

    [StringLength(50)]
    public string Category { get; set; } = "기타";

    [StringLength(200)]
    public string Title { get; set; } = null!;

    public string Content { get; set; } = null!;

    [StringLength(20)]
    public string Status { get; set; } = "Received";

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public string? Answer { get; set; }

    public long? AnsweredByUserId { get; set; }

    public DateTime? AnsweredAt { get; set; }

    [ForeignKey(nameof(UserId))]
    [InverseProperty(nameof(User.SupportInquiries))]
    public virtual User User { get; set; } = null!;

    [ForeignKey(nameof(AnsweredByUserId))]
    [InverseProperty(nameof(User.AnsweredSupportInquiries))]
    public virtual User? AnsweredByUser { get; set; }
}
