using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

public class ItemComment
{
    [Key]
    public long CommentId { get; set; }

    public long ItemId { get; set; }

    public long UserId { get; set; }

    public long? ParentCommentId { get; set; }

    [Required]
    [StringLength(500)]
    public string Content { get; set; } = null!;

    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    [ForeignKey(nameof(ItemId))]
    public virtual Item Item { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public virtual User User { get; set; } = null!;

    [ForeignKey(nameof(ParentCommentId))]
    public virtual ItemComment? ParentComment { get; set; }

    [InverseProperty(nameof(ParentComment))]
    public virtual ICollection<ItemComment> Replies { get; set; }
        = new List<ItemComment>();
}
