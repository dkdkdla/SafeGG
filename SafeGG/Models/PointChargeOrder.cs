using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

[Index("OrderNumber", Name = "UQ_PointChargeOrders_OrderNumber", IsUnique = true)]
public partial class PointChargeOrder
{
    /// <summary>
    /// 각 포인트 충전 주문을 서로 구분하기 위해 부여하는 번호
    /// </summary>
    [Key]
    public long PointChargeOrderId { get; set; }

    /// <summary>
    /// 포인트를 충전한 사람이 누구인지 Users 테이블과 연결하는 회원 번호
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 결제 요청과 결과를 서로 맞춰 확인하기 위해 사용하는 충전 주문번호
    /// </summary>
    [StringLength(50)]
    public string OrderNumber { get; set; } = null!;

    /// <summary>
    /// 회원이 포인트 충전을 위해 실제로 결제한 원화 금액
    /// </summary>
    public long PaymentAmount { get; set; }

    /// <summary>
    /// 결제가 완료되면 회원에게 지급할 포인트 수량
    /// </summary>
    public long ChargePoint { get; set; }

    /// <summary>
    /// 결제를 처리한 결제 대행 서비스 또는 제공 회사 이름
    /// </summary>
    [StringLength(30)]
    public string? PaymentProvider { get; set; }

    /// <summary>
    /// 신용카드, 계좌이체 등 회원이 사용한 결제 방법
    /// </summary>
    [StringLength(30)]
    public string? PaymentMethod { get; set; }

    /// <summary>
    /// 결제 승인 결과를 다시 조회하거나 취소할 때 사용하는 결제 식별값
    /// </summary>
    [StringLength(200)]
    public string? PaymentKey { get; set; }

    /// <summary>
    /// 결제가 대기, 완료, 실패, 취소 또는 환불 상태인지 나타내는 값
    /// </summary>
    [StringLength(20)]
    public string OrderStatus { get; set; } = null!;

    /// <summary>
    /// 포인트 충전 주문이 처음 생성된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 포인트 충전 결제가 정상 완료된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? PaidAt { get; set; }

    /// <summary>
    /// 포인트 충전 결제가 취소된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? CancelledAt { get; set; }

    /// <summary>
    /// 결제 금액 환불이 완료된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? RefundedAt { get; set; }

    [InverseProperty("PointChargeOrder")]
    public virtual ICollection<PointTransaction> PointTransactions { get; set; } = new List<PointTransaction>();

    [ForeignKey("UserId")]
    [InverseProperty("PointChargeOrders")]
    public virtual User User { get; set; } = null!;
}
