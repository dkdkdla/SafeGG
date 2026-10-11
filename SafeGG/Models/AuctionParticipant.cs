using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

[Index("AuctionId", "UserId", Name = "UQ_AuctionParticipants_Auction_User", IsUnique = true)]
[Index("ParticipationId", "AuctionId", Name = "UQ_AuctionParticipants_Participation_Auction", IsUnique = true)]
public partial class AuctionParticipant
{
    /// <summary>
    /// 회원의 경매 참가 한 건을 서로 구분하기 위해 부여하는 번호
    /// </summary>
    [Key]
    public long ParticipationId { get; set; }

    /// <summary>
    /// 회원이 어느 경매에 참가했는지 Auctions 테이블과 연결하는 경매 번호
    /// </summary>
    public long AuctionId { get; set; }

    /// <summary>
    /// 경매에 참가한 사람이 누구인지 Users 테이블과 연결하는 회원 번호
    /// </summary>
    public long UserId { get; set; }

    /// <summary>
    /// 이 회원이 경매 참가 시 실제로 동결한 보증금 포인트
    /// </summary>
    public long DepositAmount { get; set; }

    /// <summary>
    /// 보증금이 동결 중인지, 반환됐는지, 몰수됐는지 나타내는 상태
    /// </summary>
    [StringLength(20)]
    public string DepositStatus { get; set; } = null!;

    /// <summary>
    /// 회원이 경매 참가를 신청하고 보증금이 동결된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime JoinedAt { get; set; }

    /// <summary>
    /// 패찰, 경매 취소 또는 정상 거래 완료로 보증금을 돌려준 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? ReturnedAt { get; set; }

    /// <summary>
    /// 낙찰 후 거래 불이행 등으로 보증금을 몰수한 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? ForfeitedAt { get; set; }

    /// <summary>
    /// 회원의 경매 참가가 취소된 날짜와 시간이며 취소되지 않았으면 비워둠
    /// </summary>
    [Precision(0)]
    public DateTime? CancelledAt { get; set; }

    [ForeignKey("AuctionId")]
    [InverseProperty("AuctionParticipants")]
    public virtual Auction Auction { get; set; } = null!;

    [InverseProperty("AuctionParticipant")]
    public virtual ICollection<AuctionBid> AuctionBids { get; set; } = new List<AuctionBid>();

    [InverseProperty("Participation")]
    public virtual ICollection<PointTransaction> PointTransactions { get; set; } = new List<PointTransaction>();

    [ForeignKey("UserId")]
    [InverseProperty("AuctionParticipants")]
    public virtual User User { get; set; } = null!;
}
