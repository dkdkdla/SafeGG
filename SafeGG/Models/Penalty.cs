using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

public partial class Penalty
{
    /// <summary>
    /// 각 회원 제재 내역을 서로 구분하기 위해 부여하는 번호
    /// </summary>
    [Key]
    public long PenaltyId { get; set; }

    /// <summary>
    /// 제재를 받은 사람이 누구인지 Users 테이블과 연결하는 회원 번호
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 이 제재의 근거가 된 신고가 있을 경우 Reports 테이블과 연결하는 번호
    /// </summary>
    public long? ReportId { get; set; }

    /// <summary>
    /// 경고, 상품 등록 제한, 경매 제한, 일시 정지 등 적용한 제재의 종류
    /// </summary>
    [StringLength(50)]
    public string PenaltyType { get; set; } = null!;

    /// <summary>
    /// 관리자가 해당 회원에게 제재를 적용한 구체적인 이유
    /// </summary>
    [StringLength(500)]
    public string Reason { get; set; } = null!;

    /// <summary>
    /// 제재가 현재 적용 중인지, 기간이 끝났는지, 취소됐는지 나타내는 값
    /// </summary>
    [StringLength(20)]
    public string PenaltyStatus { get; set; } = null!;

    /// <summary>
    /// 제재 적용을 시작하는 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime StartAt { get; set; }

    /// <summary>
    /// 제재 적용을 끝낼 예정 날짜와 시간이며 영구 제재이면 비워둘 수 있음
    /// </summary>
    [Precision(0)]
    public DateTime? EndAt { get; set; }

    /// <summary>
    /// 현재 실제로 이 제재를 적용하고 있는지 여부(1: 적용, 0: 적용 안 함)
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// 제재 내역을 다른 이용자에게 공개할지 여부(1: 공개, 0: 비공개)
    /// </summary>
    public bool IsPublic { get; set; }

    /// <summary>
    /// 제재를 등록한 관리자가 누구인지 Users 테이블과 연결하는 회원 번호
    /// </summary>
    public long? CreatedByUserId { get; set; }

    /// <summary>
    /// 제재 내역이 처음 등록된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 제재 상태나 기간이 마지막으로 변경된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("CreatedByUserId")]
    [InverseProperty("PenaltyCreatedByUsers")]
    public virtual User? CreatedByUser { get; set; }

    [ForeignKey("ReportId")]
    [InverseProperty("Penalties")]
    public virtual Report? Report { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("PenaltyUsers")]
    public virtual User User { get; set; } = null!;
}
