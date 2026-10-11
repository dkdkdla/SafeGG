using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

public partial class Report
{
    /// <summary>
    /// 각 신고 접수 건을 서로 구분하기 위해 부여하는 번호
    /// </summary>
    [Key]
    public long ReportId { get; set; }

    /// <summary>
    /// 신고한 사람이 누구인지 Users 테이블과 연결하는 회원 번호
    /// </summary>
    public long ReporterId { get; set; }

    /// <summary>
    /// 특정 회원을 신고한 경우 신고받은 회원과 연결하는 번호
    /// </summary>
    public long? TargetUserId { get; set; }

    /// <summary>
    /// 특정 상품을 신고한 경우 신고 대상 상품과 Items 테이블을 연결하는 번호
    /// </summary>
    public long? ItemId { get; set; }

    /// <summary>
    /// 특정 거래를 신고한 경우 신고 대상 거래와 Trades 테이블을 연결하는 번호
    /// </summary>
    public long? TradeId { get; set; }

    /// <summary>
    /// 특정 경매를 신고한 경우 신고 대상 경매와 Auctions 테이블을 연결하는 번호
    /// </summary>
    public long? AuctionId { get; set; }

    /// <summary>
    /// 회원, 상품, 거래, 경매 등 무엇을 신고했는지 구분하는 값
    /// </summary>
    [StringLength(50)]
    public string ReportType { get; set; } = null!;

    /// <summary>
    /// 신고자가 선택하거나 입력한 핵심 신고 사유
    /// </summary>
    [StringLength(500)]
    public string Reason { get; set; } = null!;

    /// <summary>
    /// 문제가 발생한 상황을 신고자가 자세히 작성한 내용
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// 신고 내용을 확인할 수 있는 사진이나 파일이 저장된 위치 또는 인터넷 주소
    /// </summary>
    [StringLength(500)]
    public string? EvidenceUrl { get; set; }

    /// <summary>
    /// 신고가 접수, 검토 중, 처리 완료 또는 기각 상태인지 나타내는 값
    /// </summary>
    [StringLength(20)]
    public string ReportStatus { get; set; } = null!;

    /// <summary>
    /// 신고를 검토하고 처리한 관리자가 누구인지 Users 테이블과 연결하는 회원 번호
    /// </summary>
    public long? ProcessedByUserId { get; set; }

    /// <summary>
    /// 관리자가 신고를 검토하며 남긴 판단 내용이나 처리 기록
    /// </summary>
    public string? AdminMemo { get; set; }

    /// <summary>
    /// 신고가 처음 접수된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 관리자가 신고 처리 결과를 최종 확정한 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? ProcessedAt { get; set; }

    [ForeignKey("AuctionId")]
    [InverseProperty("Reports")]
    public virtual Auction? Auction { get; set; }

    [ForeignKey("ItemId")]
    [InverseProperty("Reports")]
    public virtual Item? Item { get; set; }

    [InverseProperty("Report")]
    public virtual ICollection<Penalty> Penalties { get; set; } = new List<Penalty>();

    [ForeignKey("ProcessedByUserId")]
    [InverseProperty("ReportProcessedByUsers")]
    public virtual User? ProcessedByUser { get; set; }

    [ForeignKey("ReporterId")]
    [InverseProperty("ReportReporters")]
    public virtual User Reporter { get; set; } = null!;

    [ForeignKey("TargetUserId")]
    [InverseProperty("ReportTargetUsers")]
    public virtual User? TargetUser { get; set; }

    [ForeignKey("TradeId")]
    [InverseProperty("Reports")]
    public virtual Trade? Trade { get; set; }
}
