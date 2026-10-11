using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

[Index("Email", Name = "UQ_Users_Email", IsUnique = true)]
[Index("Nickname", Name = "UQ_Users_Nickname", IsUnique = true)]
public partial class User
{
    /// <summary>
    /// 각 회원을 서로 구분하기 위해 부여하는 회원 번호
    /// </summary>
    [Key]
    public long UserId { get; set; }

    /// <summary>
    /// 회원에게 적용된 상인 등급을 MerchantGrades 테이블과 연결하는 번호
    /// </summary>
    public int? MerchantGradeId { get; set; }

    /// <summary>
    /// 회원이 로그인하고 안내 메일을 받을 때 사용하는 이메일 주소
    /// </summary>
    [StringLength(100)]
    public string Email { get; set; } = null!;

    /// <summary>
    /// 실제 비밀번호를 그대로 저장하지 않고 안전하게 변환해 저장한 값
    /// </summary>
    [StringLength(255)]
    public string PasswordHash { get; set; } = null!;

    /// <summary>
    /// 다른 이용자에게 표시되는 회원의 활동 이름
    /// </summary>
    [StringLength(50)]
    public string Nickname { get; set; } = null!;

    /// <summary>
    /// 본인 확인이나 연락에 사용하는 회원의 휴대전화 번호
    /// </summary>
    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    /// <summary>
    /// 회원 프로필 사진이 저장된 위치 또는 인터넷 주소
    /// </summary>
    [StringLength(500)]
    public string? ProfileImageUrl { get; set; }

    /// <summary>
    /// 일반 회원인지 관리자인지 구분하는 권한 값(User: 일반 회원, Admin: 관리자)
    /// </summary>
    [StringLength(20)]
    public string Role { get; set; } = null!;

    /// <summary>
    /// 거래 결과와 후기 등을 바탕으로 계산한 회원의 신뢰도 점수
    /// </summary>
    public int TrustScore { get; set; }

    /// <summary>
    /// 현재 회원이 경매 보증금 등에 바로 사용할 수 있는 포인트
    /// </summary>
    public long AvailablePointBalance { get; set; }

    /// <summary>
    /// 경매 참가 보증금으로 묶여 있어 현재 사용할 수 없는 포인트
    /// </summary>
    public long FrozenPointBalance { get; set; }

    /// <summary>
    /// 회원이 정상 이용 중인지, 이용 정지 또는 탈퇴 상태인지 나타내는 값
    /// </summary>
    [StringLength(20)]
    public string UserStatus { get; set; } = null!;

    /// <summary>
    /// 회원 가입이 완료된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 회원 정보가 마지막으로 변경된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// 회원이 가장 최근에 로그인한 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? LastLoginAt { get; set; }

    /// <summary>
    /// 회원 탈퇴가 처리된 날짜와 시간이며 탈퇴하지 않았으면 비워둠
    /// </summary>
    [Precision(0)]
    public DateTime? WithdrawnAt { get; set; }

    [InverseProperty("User")]
    public virtual ICollection<AuctionParticipant> AuctionParticipants { get; set; } = new List<AuctionParticipant>();

    [InverseProperty("Winner")]
    public virtual ICollection<Auction> Auctions { get; set; } = new List<Auction>();

    [InverseProperty("Seller")]
    public virtual ICollection<Item> Items { get; set; } = new List<Item>();

    [InverseProperty("User")]
    public virtual ICollection<ItemComment> ItemComments { get; set; } = new List<ItemComment>();

    [ForeignKey("MerchantGradeId")]
    [InverseProperty("Users")]
    public virtual MerchantGrade? MerchantGrade { get; set; }

    [InverseProperty("CreatedByUser")]
    public virtual ICollection<Penalty> PenaltyCreatedByUsers { get; set; } = new List<Penalty>();

    [InverseProperty("User")]
    public virtual ICollection<Penalty> PenaltyUsers { get; set; } = new List<Penalty>();

    [InverseProperty("User")]
    public virtual ICollection<PointChargeOrder> PointChargeOrders { get; set; } = new List<PointChargeOrder>();

    [InverseProperty("User")]
    public virtual ICollection<PointTransaction> PointTransactions { get; set; } = new List<PointTransaction>();

    [InverseProperty("User")]
    public virtual ICollection<SupportInquiry> SupportInquiries { get; set; } = new List<SupportInquiry>();

    [InverseProperty("AnsweredByUser")]
    public virtual ICollection<SupportInquiry> AnsweredSupportInquiries { get; set; } = new List<SupportInquiry>();

    [InverseProperty("ProcessedByUser")]
    public virtual ICollection<Report> ReportProcessedByUsers { get; set; } = new List<Report>();

    [InverseProperty("Reporter")]
    public virtual ICollection<Report> ReportReporters { get; set; } = new List<Report>();

    [InverseProperty("TargetUser")]
    public virtual ICollection<Report> ReportTargetUsers { get; set; } = new List<Report>();

    [InverseProperty("TargetUser")]
    public virtual ICollection<Review> ReviewTargetUsers { get; set; } = new List<Review>();

    [InverseProperty("Writer")]
    public virtual ICollection<Review> ReviewWriters { get; set; } = new List<Review>();

    [InverseProperty("Buyer")]
    public virtual ICollection<Trade> TradeBuyers { get; set; } = new List<Trade>();

    [InverseProperty("Seller")]
    public virtual ICollection<Trade> TradeSellers { get; set; } = new List<Trade>();
}
