using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

[Index("TradeId", "WriterId", Name = "UQ_Reviews_Trade_Writer", IsUnique = true)]
public partial class Review
{
    /// <summary>
    /// 각 거래 후기를 서로 구분하기 위해 부여하는 번호
    /// </summary>
    [Key]
    public long ReviewId { get; set; }

    /// <summary>
    /// 어느 거래에 대한 후기인지 Trades 테이블과 연결하는 거래 번호
    /// </summary>
    public long TradeId { get; set; }

    /// <summary>
    /// 후기를 작성한 사람이 누구인지 Users 테이블과 연결하는 회원 번호
    /// </summary>
    public long WriterId { get; set; }

    /// <summary>
    /// 후기로 평가받는 상대방이 누구인지 Users 테이블과 연결하는 회원 번호
    /// </summary>
    public long TargetUserId { get; set; }

    /// <summary>
    /// 거래 상대방에게 준 점수
    /// </summary>
    public byte Rating { get; set; }

    public bool IsRecommended { get; set; }

    /// <summary>
    /// 거래를 진행한 경험과 상대방에 대해 작성한 후기 내용
    /// </summary>
    [StringLength(1000)]
    public string? Content { get; set; }

    /// <summary>
    /// 이 후기를 다른 이용자에게 공개할지 여부(1: 공개, 0: 숨김)
    /// </summary>
    public bool IsVisible { get; set; }

    /// <summary>
    /// 후기가 처음 작성된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 후기 내용이 마지막으로 변경된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("TargetUserId")]
    [InverseProperty("ReviewTargetUsers")]
    public virtual User TargetUser { get; set; } = null!;

    [ForeignKey("TradeId")]
    [InverseProperty("Reviews")]
    public virtual Trade Trade { get; set; } = null!;

    [ForeignKey("WriterId")]
    [InverseProperty("ReviewWriters")]
    public virtual User Writer { get; set; } = null!;
}
