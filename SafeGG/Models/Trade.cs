using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

public partial class Trade
{
    /// <summary>
    /// 각 실제 거래를 서로 구분하기 위해 부여하는 거래 번호
    /// </summary>
    [Key]
    public long TradeId { get; set; }

    /// <summary>
    /// 어떤 상품을 거래하는지 Items 테이블과 연결하는 상품 번호
    /// </summary>
    public long ItemId { get; set; }

    /// <summary>
    /// 경매 낙찰로 시작된 거래일 때 원래 경매와 연결하는 번호이며 일반 거래이면 비워둠
    /// </summary>
    public long? AuctionId { get; set; }

    /// <summary>
    /// 상품을 구매하는 사람이 누구인지 Users 테이블과 연결하는 회원 번호
    /// </summary>
    public long BuyerId { get; set; }

    /// <summary>
    /// 상품을 판매하는 사람이 누구인지 Users 테이블과 연결하는 회원 번호
    /// </summary>
    public long SellerId { get; set; }

    /// <summary>
    /// 정가 상품의 일반 거래인지 경매 낙찰 거래인지 구분하는 값
    /// </summary>
    [StringLength(20)]
    public string TradeType { get; set; } = null!;

    /// <summary>
    /// 구매자와 판매자 사이에 최종 확정된 거래금액
    /// </summary>
    public long TradeAmount { get; set; }

    /// <summary>
    /// 거래 요청, 판매자 수락, 전달 중, 구매확정 대기, 완료, 취소 등 현재 진행 단계
    /// </summary>
    [StringLength(30)]
    public string TradeStatus { get; set; } = null!;

    /// <summary>
    /// 낙찰자나 구매자가 결제 또는 구매 절차를 끝내야 하는 마지막 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? PurchaseDeadlineAt { get; set; }

    /// <summary>
    /// 구매자가 판매자에게 거래를 요청한 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime RequestedAt { get; set; }

    /// <summary>
    /// 판매자가 거래 요청을 수락한 날짜와 시간이며 아직 수락 전이면 비워둠
    /// </summary>
    [Precision(0)]
    public DateTime? AcceptedAt { get; set; }

    /// <summary>
    /// 판매자가 게임 아이템 전달을 완료했다고 처리한 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? DeliveredAt { get; set; }

    /// <summary>
    /// 구매자가 전달을 확인해 거래가 최종 완료된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? CompletedAt { get; set; }

    /// <summary>
    /// 거래가 취소되거나 실패 처리된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? CancelledAt { get; set; }

    /// <summary>
    /// 거래가 취소되거나 실패한 구체적인 이유
    /// </summary>
    [StringLength(500)]
    public string? CancelReason { get; set; }

    /// <summary>
    /// 거래 정보 한 건이 처음 생성된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 거래 정보나 진행 상태가 마지막으로 변경된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? UpdatedAt { get; set; }

    [ForeignKey("AuctionId")]
    [InverseProperty("Trade")]
    public virtual Auction? Auction { get; set; }

    [ForeignKey("BuyerId")]
    [InverseProperty("TradeBuyers")]
    public virtual User Buyer { get; set; } = null!;

    [ForeignKey("ItemId")]
    [InverseProperty("Trades")]
    public virtual Item Item { get; set; } = null!;

    [InverseProperty("Trade")]
    public virtual ICollection<Report> Reports { get; set; } = new List<Report>();

    [InverseProperty("Trade")]
    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    [ForeignKey("SellerId")]
    [InverseProperty("TradeSellers")]
    public virtual User Seller { get; set; } = null!;
}
