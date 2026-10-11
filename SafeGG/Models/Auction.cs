using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

[Index("ItemId", Name = "UQ_Auctions_ItemId", IsUnique = true)]
public partial class Auction
{
    /// <summary>
    /// 각 경매를 서로 구분하기 위해 부여하는 경매 번호
    /// </summary>
    [Key]
    public long AuctionId { get; set; }

    /// <summary>
    /// 어떤 상품을 경매로 판매하는지 Items 테이블과 연결하는 상품 번호
    /// </summary>
    public long ItemId { get; set; }

    /// <summary>
    /// 경매가 시작될 때 처음 제시되는 가격
    /// </summary>
    public long StartPrice { get; set; }

    /// <summary>
    /// 다음 입찰자가 현재 최고 입찰금액보다 최소한 더 올려야 하는 금액
    /// </summary>
    public long MinimumBidUnit { get; set; }

    /// <summary>
    /// 경매 참가 보증금을 시작가의 몇 퍼센트로 계산할지 나타내는 비율
    /// </summary>
    [Column(TypeName = "decimal(5, 2)")]
    public decimal DepositRate { get; set; }

    /// <summary>
    /// 경매에 참가할 때 회원 포인트에서 실제로 동결할 보증금 금액
    /// </summary>
    public long DepositAmount { get; set; }

    /// <summary>
    /// 경매 입찰을 시작할 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime StartAt { get; set; }

    /// <summary>
    /// 경매 입찰을 마감할 예정 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime EndAt { get; set; }

    /// <summary>
    /// 경매가 시작 전, 진행 중, 낙찰, 유찰, 취소 또는 완료 상태인지 나타내는 값
    /// </summary>
    [StringLength(20)]
    public string AuctionStatus { get; set; } = null!;

    /// <summary>
    /// 최종 낙찰자가 누구인지 Users 테이블과 연결하는 회원 번호이며 아직 낙찰 전이면 비워둠
    /// </summary>
    public long? WinnerId { get; set; }

    /// <summary>
    /// 경매가 끝난 뒤 확정된 최종 낙찰금액이며 낙찰 전이나 유찰이면 비워둠
    /// </summary>
    public long? FinalPrice { get; set; }

    /// <summary>
    /// 경매 정보가 처음 생성된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 경매 정보가 마지막으로 변경된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// 낙찰 결과와 후속 처리가 모두 완료된 날짜와 시간이며 완료 전이면 비워둠
    /// </summary>
    [Precision(0)]
    public DateTime? CompletedAt { get; set; }

    [InverseProperty("Auction")]
    public virtual ICollection<AuctionParticipant> AuctionParticipants { get; set; } = new List<AuctionParticipant>();

    [ForeignKey("ItemId")]
    [InverseProperty("Auction")]
    public virtual Item Item { get; set; } = null!;

    [InverseProperty("Auction")]
    public virtual ICollection<Report> Reports { get; set; } = new List<Report>();

    [InverseProperty("Auction")]
    public virtual Trade? Trade { get; set; }

    [ForeignKey("WinnerId")]
    [InverseProperty("Auctions")]
    public virtual User? Winner { get; set; }
}
