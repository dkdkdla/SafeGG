using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

public partial class PointTransaction
{
    /// <summary>
    /// 각 포인트 변동 내역을 서로 구분하기 위해 부여하는 번호
    /// </summary>
    [Key]
    public long PointTransactionId { get; set; }

    /// <summary>
    /// 어느 회원의 포인트가 변했는지 Users 테이블과 연결하는 회원 번호
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 포인트 충전으로 생긴 내역일 때 원래 충전 주문과 연결하는 번호
    /// </summary>
    public long? PointChargeOrderId { get; set; }

    /// <summary>
    /// 경매 보증금 처리로 생긴 내역일 때 원래 경매 참가 기록과 연결하는 번호
    /// </summary>
    public long? ParticipationId { get; set; }

    /// <summary>
    /// 포인트가 충전, 동결, 반환, 몰수, 환불 또는 관리자 조정된 이유를 구분하는 값
    /// </summary>
    [StringLength(20)]
    public string TransactionType { get; set; } = null!;

    /// <summary>
    /// 이 처리로 바로 사용할 수 있는 포인트가 얼마나 늘거나 줄었는지 나타내는 값
    /// </summary>
    public long AvailablePointChange { get; set; }

    /// <summary>
    /// 이 처리로 동결된 포인트가 얼마나 늘거나 줄었는지 나타내는 값
    /// </summary>
    public long FrozenPointChange { get; set; }

    /// <summary>
    /// 이 포인트 처리가 끝난 직후 회원이 사용할 수 있는 포인트 잔액
    /// </summary>
    public long AvailableBalanceAfter { get; set; }

    /// <summary>
    /// 이 포인트 처리가 끝난 직후 동결되어 있는 포인트 잔액
    /// </summary>
    public long FrozenBalanceAfter { get; set; }

    /// <summary>
    /// 포인트가 변한 이유나 관리자 처리 내용을 사람이 읽을 수 있게 적은 설명
    /// </summary>
    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// 포인트가 실제로 증가, 감소 또는 이동 처리된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    [ForeignKey("ParticipationId")]
    [InverseProperty("PointTransactions")]
    public virtual AuctionParticipant? Participation { get; set; }

    [ForeignKey("PointChargeOrderId")]
    [InverseProperty("PointTransactions")]
    public virtual PointChargeOrder? PointChargeOrder { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("PointTransactions")]
    public virtual User User { get; set; } = null!;
}
