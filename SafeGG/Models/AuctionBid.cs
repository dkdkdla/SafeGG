using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

public partial class AuctionBid
{
    /// <summary>
    /// 각 입찰 기록을 서로 구분하기 위해 부여하는 번호
    /// </summary>
    [Key]
    public long BidId { get; set; }

    /// <summary>
    /// 어느 경매에 제출한 입찰인지 Auctions 테이블과 연결하는 경매 번호
    /// </summary>
    public long AuctionId { get; set; }

    /// <summary>
    /// 어떤 참가자가 입찰했는지 AuctionParticipants 테이블과 연결하는 참가 기록 번호
    /// </summary>
    public long ParticipationId { get; set; }

    /// <summary>
    /// 참가자가 해당 입찰에서 제시한 금액
    /// </summary>
    public long BidAmount { get; set; }

    /// <summary>
    /// 입찰이 등록된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    [ForeignKey("ParticipationId, AuctionId")]
    [InverseProperty("AuctionBids")]
    public virtual AuctionParticipant AuctionParticipant { get; set; } = null!;
}
