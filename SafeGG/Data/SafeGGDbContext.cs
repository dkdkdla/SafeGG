using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using SafeGG.Models;

namespace SafeGG.Data;

public partial class SafeGGDbContext : DbContext
{
    public SafeGGDbContext(DbContextOptions<SafeGGDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Auction> Auctions { get; set; }

    public virtual DbSet<AuctionBid> AuctionBids { get; set; }

    public virtual DbSet<AuctionParticipant> AuctionParticipants { get; set; }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<Game> Games { get; set; }

    public virtual DbSet<Item> Items { get; set; }

    public virtual DbSet<ItemComment> ItemComments { get; set; }

    public virtual DbSet<MerchantGrade> MerchantGrades { get; set; }

    public virtual DbSet<Penalty> Penalties { get; set; }

    public virtual DbSet<PointChargeOrder> PointChargeOrders { get; set; }

    public virtual DbSet<PointTransaction> PointTransactions { get; set; }

    public virtual DbSet<Report> Reports { get; set; }

    public virtual DbSet<Review> Reviews { get; set; }

    public virtual DbSet<Server> Servers { get; set; }

    public virtual DbSet<SupportInquiry> SupportInquiries { get; set; }

    public virtual DbSet<Trade> Trades { get; set; }

    public virtual DbSet<TradeDifficultyRule> TradeDifficultyRules { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserVerification> UserVerifications { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Auction>(entity =>
        {
            entity.Property(e => e.AuctionId).HasComment("각 경매를 서로 구분하기 위해 부여하는 경매 번호");
            entity.Property(e => e.AuctionStatus)
                .HasDefaultValue("Scheduled")
                .HasComment("경매가 시작 전, 진행 중, 낙찰, 유찰, 취소 또는 완료 상태인지 나타내는 값");
            entity.Property(e => e.CompletedAt).HasComment("낙찰 결과와 후속 처리가 모두 완료된 날짜와 시간이며 완료 전이면 비워둠");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("경매 정보가 처음 생성된 날짜와 시간");
            entity.Property(e => e.DepositAmount).HasComment("경매에 참가할 때 회원 포인트에서 실제로 동결할 보증금 금액");
            entity.Property(e => e.DepositRate)
                .HasDefaultValue(10.00m)
                .HasComment("경매 참가 보증금을 시작가의 몇 퍼센트로 계산할지 나타내는 비율");
            entity.Property(e => e.EndAt).HasComment("경매 입찰을 마감할 예정 날짜와 시간");
            entity.Property(e => e.FinalPrice).HasComment("경매가 끝난 뒤 확정된 최종 낙찰금액이며 낙찰 전이나 유찰이면 비워둠");
            entity.Property(e => e.ItemId).HasComment("어떤 상품을 경매로 판매하는지 Items 테이블과 연결하는 상품 번호");
            entity.Property(e => e.MinimumBidUnit).HasComment("다음 입찰자가 현재 최고 입찰금액보다 최소한 더 올려야 하는 금액");
            entity.Property(e => e.StartAt).HasComment("경매 입찰을 시작할 날짜와 시간");
            entity.Property(e => e.StartPrice).HasComment("경매가 시작될 때 처음 제시되는 가격");
            entity.Property(e => e.UpdatedAt).HasComment("경매 정보가 마지막으로 변경된 날짜와 시간");
            entity.Property(e => e.WinnerId).HasComment("최종 낙찰자가 누구인지 Users 테이블과 연결하는 회원 번호이며 아직 낙찰 전이면 비워둠");

            entity.HasOne(d => d.Item).WithOne(p => p.Auction)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Auctions_Items");

            entity.HasOne(d => d.Winner).WithMany(p => p.Auctions).HasConstraintName("FK_Auctions_Winner");
        });

        modelBuilder.Entity<AuctionBid>(entity =>
        {
            entity.Property(e => e.BidId).HasComment("각 입찰 기록을 서로 구분하기 위해 부여하는 번호");
            entity.Property(e => e.AuctionId).HasComment("어느 경매에 제출한 입찰인지 Auctions 테이블과 연결하는 경매 번호");
            entity.Property(e => e.BidAmount).HasComment("참가자가 해당 입찰에서 제시한 금액");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("입찰이 등록된 날짜와 시간");
            entity.Property(e => e.ParticipationId).HasComment("어떤 참가자가 입찰했는지 AuctionParticipants 테이블과 연결하는 참가 기록 번호");

            entity.HasOne(d => d.AuctionParticipant).WithMany(p => p.AuctionBids)
                .HasPrincipalKey(p => new { p.ParticipationId, p.AuctionId })
                .HasForeignKey(d => new { d.ParticipationId, d.AuctionId })
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AuctionBids_AuctionParticipants");
        });

        modelBuilder.Entity<AuctionParticipant>(entity =>
        {
            entity.Property(e => e.ParticipationId).HasComment("회원의 경매 참가 한 건을 서로 구분하기 위해 부여하는 번호");
            entity.Property(e => e.AuctionId).HasComment("회원이 어느 경매에 참가했는지 Auctions 테이블과 연결하는 경매 번호");
            entity.Property(e => e.CancelledAt).HasComment("회원의 경매 참가가 취소된 날짜와 시간이며 취소되지 않았으면 비워둠");
            entity.Property(e => e.DepositAmount).HasComment("이 회원이 경매 참가 시 실제로 동결한 보증금 포인트");
            entity.Property(e => e.DepositStatus)
                .HasDefaultValue("Frozen")
                .HasComment("보증금이 동결 중인지, 반환됐는지, 몰수됐는지 나타내는 상태");
            entity.Property(e => e.ForfeitedAt).HasComment("낙찰 후 거래 불이행 등으로 보증금을 몰수한 날짜와 시간");
            entity.Property(e => e.JoinedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("회원이 경매 참가를 신청하고 보증금이 동결된 날짜와 시간");
            entity.Property(e => e.ReturnedAt).HasComment("패찰, 경매 취소 또는 정상 거래 완료로 보증금을 돌려준 날짜와 시간");
            entity.Property(e => e.UserId).HasComment("경매에 참가한 사람이 누구인지 Users 테이블과 연결하는 회원 번호");

            entity.HasOne(d => d.Auction).WithMany(p => p.AuctionParticipants)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AuctionParticipants_Auctions");

            entity.HasOne(d => d.User).WithMany(p => p.AuctionParticipants)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_AuctionParticipants_Users");
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(e => e.CategoryId).HasComment("각 상품 카테고리를 서로 구분하기 위해 부여하는 번호");
            entity.Property(e => e.CategoryName).HasComment("게임머니, 무기, 방어구, 스킨 등 상품을 나누는 분류 이름");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("카테고리 정보가 처음 등록된 날짜와 시간");
            entity.Property(e => e.DefaultImagePath)
                .HasDefaultValue("/images/categories/default.png")
                .HasComment("판매자가 상품 사진을 올리지 않았을 때 대신 표시할 카테고리 기본 이미지 위치");
            entity.Property(e => e.Description).HasComment("이 카테고리에 어떤 상품이 포함되는지 설명하는 내용");
            entity.Property(e => e.DisplayOrder).HasComment("카테고리 목록을 화면에 표시할 순서이며 숫자가 작을수록 먼저 표시");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasComment("상품 등록과 검색에서 이 카테고리를 사용할 수 있는지 여부");
        });

        modelBuilder.Entity<Game>(entity =>
        {
            entity.Property(e => e.GameId).HasComment("각 게임을 서로 구분하기 위해 부여하는 게임 번호");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("게임 정보가 처음 등록된 날짜와 시간");
            entity.Property(e => e.Description).HasComment("해당 게임에 대한 간단한 소개나 거래 안내 내용");
            entity.Property(e => e.DisplayOrder).HasComment("게임 목록을 화면에 표시할 순서이며 숫자가 작을수록 먼저 표시");
            entity.Property(e => e.GameImageUrl).HasComment("게임 목록과 메인 화면에 표시할 대표 이미지의 저장 위치 또는 인터넷 주소");
            entity.Property(e => e.GameName).HasComment("플랫폼에서 아이템 거래를 지원하는 게임 이름");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasComment("현재 이 게임의 상품을 등록하고 조회할 수 있는지 여부");
            entity.Property(e => e.IsPopular).HasComment("메인 화면의 인기 게임 영역에 표시할지 여부(1: 표시, 0: 표시 안 함)");
            entity.Property(e => e.UpdatedAt).HasComment("게임 정보가 마지막으로 변경된 날짜와 시간");
        });

        modelBuilder.Entity<Item>(entity =>
        {
            entity.Property(e => e.ItemId).HasComment("각 판매 게시글을 서로 구분하기 위해 부여하는 상품 번호");
            entity.Property(e => e.CategoryId).HasComment("이 상품이 게임머니, 무기 등 어떤 종류인지 Categories 테이블과 연결하는 번호");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("판매 게시글이 처음 등록된 날짜와 시간");
            entity.Property(e => e.DeletedAt).HasComment("상품을 실제로 지우지 않고 삭제된 것으로 처리한 날짜와 시간이며 삭제되지 않았으면 비워둠");
            entity.Property(e => e.Description).HasComment("판매자가 작성한 상품 상태, 전달 방법 등 자세한 설명");
            entity.Property(e => e.GameId).HasComment("이 상품이 어느 게임의 상품인지 Games 테이블과 연결하는 게임 번호");
            entity.Property(e => e.ImagePath).HasComment("판매자가 올린 이미지 또는 카테고리 기본 이미지의 저장 위치");
            entity.Property(e => e.ItemName).HasComment("판매자가 거래하려는 게임 아이템의 이름");
            entity.Property(e => e.ItemStatus)
                .HasDefaultValue("OnSale")
                .HasComment("상품이 판매 중, 거래 중, 판매 완료, 취소 또는 숨김 상태인지 나타내는 값");
            entity.Property(e => e.Price).HasComment("일반 판매 방식일 때 구매자가 지불해야 하는 상품 가격");
            entity.Property(e => e.Quantity)
                .HasDefaultValue(1)
                .HasComment("판매하려는 아이템이나 게임머니의 수량");
            entity.Property(e => e.SaleType).HasComment("정해진 가격으로 판매하는지 경매로 판매하는지 구분하는 값");
            entity.Property(e => e.SellerId).HasComment("상품을 등록한 판매자가 누구인지 Users 테이블과 연결하는 회원 번호");
            entity.Property(e => e.ServerId).HasComment("이 상품을 어느 게임 서버에서 거래하는지 Servers 테이블과 연결하는 번호");
            entity.Property(e => e.UpdatedAt).HasComment("상품 정보가 마지막으로 변경된 날짜와 시간");
            entity.Property(e => e.ViewCount).HasComment("이 상품 상세 페이지를 이용자가 조회한 횟수");

            entity.HasOne(d => d.Category).WithMany(p => p.Items)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Items_Categories");

            entity.HasOne(d => d.Game).WithMany(p => p.Items)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Items_Games");

            entity.HasOne(d => d.Seller).WithMany(p => p.Items)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Items_Users");

            entity.HasOne(d => d.Server).WithMany(p => p.Items).HasConstraintName("FK_Items_Servers");
        });

        modelBuilder.Entity<ItemComment>(entity =>
        {
            entity.HasKey(e => e.CommentId)
                .HasName("PK_ItemComments");

            entity.HasIndex(
                    e => new { e.ItemId, e.CreatedAt },
                    "IX_ItemComments_ItemId_CreatedAt"
                )
                .IsDescending(false, true);

            entity.HasIndex(
                    e => new { e.ParentCommentId, e.CreatedAt },
                    "IX_ItemComments_ParentCommentId_CreatedAt"
                );

            entity.Property(e => e.Content)
                .HasMaxLength(500);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.Item)
                .WithMany(p => p.ItemComments)
                .HasForeignKey(d => d.ItemId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_ItemComments_Items");

            entity.HasOne(d => d.User)
                .WithMany(p => p.ItemComments)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_ItemComments_Users");

            entity.HasOne(d => d.ParentComment)
                .WithMany(p => p.Replies)
                .HasForeignKey(d => d.ParentCommentId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_ItemComments_ParentComment");
        });

        modelBuilder.Entity<MerchantGrade>(entity =>
        {
            entity.Property(e => e.MerchantGradeId).HasComment("각 상인 등급을 서로 구분하기 위해 부여하는 번호");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("이 상인 등급 정보가 처음 등록된 날짜와 시간");
            entity.Property(e => e.DisplayOrder).HasComment("등급 목록을 화면에 표시할 순서이며 숫자가 작을수록 먼저 표시");
            entity.Property(e => e.GradeName).HasComment("화면에 표시되는 상인 등급 이름");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasComment("현재 이 등급을 사용할 수 있는지 여부(1: 사용, 0: 사용 안 함)");
            entity.Property(e => e.MinimumCompletedTrades).HasComment("이 등급으로 올라가기 위해 필요한 최소 거래 완료 횟수");
            entity.Property(e => e.MinimumTradeAmount).HasComment("이 등급으로 올라가기 위해 필요한 최소 누적 거래금액");
        });

        modelBuilder.Entity<Penalty>(entity =>
        {
            entity.Property(e => e.PenaltyId).HasComment("각 회원 제재 내역을 서로 구분하기 위해 부여하는 번호");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("제재 내역이 처음 등록된 날짜와 시간");
            entity.Property(e => e.CreatedByUserId).HasComment("제재를 등록한 관리자가 누구인지 Users 테이블과 연결하는 회원 번호");
            entity.Property(e => e.EndAt).HasComment("제재 적용을 끝낼 예정 날짜와 시간이며 영구 제재이면 비워둘 수 있음");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasComment("현재 실제로 이 제재를 적용하고 있는지 여부(1: 적용, 0: 적용 안 함)");
            entity.Property(e => e.IsPublic).HasComment("제재 내역을 다른 이용자에게 공개할지 여부(1: 공개, 0: 비공개)");
            entity.Property(e => e.PenaltyStatus)
                .HasDefaultValue("Active")
                .HasComment("제재가 현재 적용 중인지, 기간이 끝났는지, 취소됐는지 나타내는 값");
            entity.Property(e => e.PenaltyType).HasComment("경고, 상품 등록 제한, 경매 제한, 일시 정지 등 적용한 제재의 종류");
            entity.Property(e => e.Reason).HasComment("관리자가 해당 회원에게 제재를 적용한 구체적인 이유");
            entity.Property(e => e.ReportId).HasComment("이 제재의 근거가 된 신고가 있을 경우 Reports 테이블과 연결하는 번호");
            entity.Property(e => e.StartAt).HasComment("제재 적용을 시작하는 날짜와 시간");
            entity.Property(e => e.UpdatedAt).HasComment("제재 상태나 기간이 마지막으로 변경된 날짜와 시간");
            entity.Property(e => e.UserId).HasComment("제재를 받은 사람이 누구인지 Users 테이블과 연결하는 회원 번호");

            entity.HasOne(d => d.CreatedByUser).WithMany(p => p.PenaltyCreatedByUsers).HasConstraintName("FK_Penalties_CreatedByUser");

            entity.HasOne(d => d.Report).WithMany(p => p.Penalties).HasConstraintName("FK_Penalties_Reports");

            entity.HasOne(d => d.User).WithMany(p => p.PenaltyUsers)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Penalties_Users");
        });

        modelBuilder.Entity<PointChargeOrder>(entity =>
        {
            entity.HasIndex(e => e.PaymentKey, "UX_PointChargeOrders_PaymentKey")
                .IsUnique()
                .HasFilter("([PaymentKey] IS NOT NULL)");

            entity.Property(e => e.PointChargeOrderId).HasComment("각 포인트 충전 주문을 서로 구분하기 위해 부여하는 번호");
            entity.Property(e => e.CancelledAt).HasComment("포인트 충전 결제가 취소된 날짜와 시간");
            entity.Property(e => e.ChargePoint).HasComment("결제가 완료되면 회원에게 지급할 포인트 수량");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("포인트 충전 주문이 처음 생성된 날짜와 시간");
            entity.Property(e => e.OrderNumber).HasComment("결제 요청과 결과를 서로 맞춰 확인하기 위해 사용하는 충전 주문번호");
            entity.Property(e => e.OrderStatus)
                .HasDefaultValue("Pending")
                .HasComment("결제가 대기, 완료, 실패, 취소 또는 환불 상태인지 나타내는 값");
            entity.Property(e => e.PaidAt).HasComment("포인트 충전 결제가 정상 완료된 날짜와 시간");
            entity.Property(e => e.PaymentAmount).HasComment("회원이 포인트 충전을 위해 실제로 결제한 원화 금액");
            entity.Property(e => e.PaymentKey).HasComment("결제 승인 결과를 다시 조회하거나 취소할 때 사용하는 결제 식별값");
            entity.Property(e => e.PaymentMethod).HasComment("신용카드, 계좌이체 등 회원이 사용한 결제 방법");
            entity.Property(e => e.PaymentProvider).HasComment("결제를 처리한 결제 대행 서비스 또는 제공 회사 이름");
            entity.Property(e => e.RefundedAt).HasComment("결제 금액 환불이 완료된 날짜와 시간");
            entity.Property(e => e.UserId).HasComment("포인트를 충전한 사람이 누구인지 Users 테이블과 연결하는 회원 번호");

            entity.HasOne(d => d.User).WithMany(p => p.PointChargeOrders)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PointChargeOrders_Users");
        });

        modelBuilder.Entity<PointTransaction>(entity =>
        {
            entity.Property(e => e.PointTransactionId).HasComment("각 포인트 변동 내역을 서로 구분하기 위해 부여하는 번호");
            entity.Property(e => e.AvailableBalanceAfter).HasComment("이 포인트 처리가 끝난 직후 회원이 사용할 수 있는 포인트 잔액");
            entity.Property(e => e.AvailablePointChange).HasComment("이 처리로 바로 사용할 수 있는 포인트가 얼마나 늘거나 줄었는지 나타내는 값");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("포인트가 실제로 증가, 감소 또는 이동 처리된 날짜와 시간");
            entity.Property(e => e.Description).HasComment("포인트가 변한 이유나 관리자 처리 내용을 사람이 읽을 수 있게 적은 설명");
            entity.Property(e => e.FrozenBalanceAfter).HasComment("이 포인트 처리가 끝난 직후 동결되어 있는 포인트 잔액");
            entity.Property(e => e.FrozenPointChange).HasComment("이 처리로 동결된 포인트가 얼마나 늘거나 줄었는지 나타내는 값");
            entity.Property(e => e.ParticipationId).HasComment("경매 보증금 처리로 생긴 내역일 때 원래 경매 참가 기록과 연결하는 번호");
            entity.Property(e => e.PointChargeOrderId).HasComment("포인트 충전으로 생긴 내역일 때 원래 충전 주문과 연결하는 번호");
            entity.Property(e => e.TransactionType).HasComment("포인트가 충전, 동결, 반환, 몰수, 환불 또는 관리자 조정된 이유를 구분하는 값");
            entity.Property(e => e.UserId).HasComment("어느 회원의 포인트가 변했는지 Users 테이블과 연결하는 회원 번호");

            entity.HasOne(d => d.Participation).WithMany(p => p.PointTransactions).HasConstraintName("FK_PointTransactions_Participants");

            entity.HasOne(d => d.PointChargeOrder).WithMany(p => p.PointTransactions).HasConstraintName("FK_PointTransactions_ChargeOrders");

            entity.HasOne(d => d.User).WithMany(p => p.PointTransactions)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PointTransactions_Users");
        });

        modelBuilder.Entity<Report>(entity =>
        {
            entity.Property(e => e.ReportId).HasComment("각 신고 접수 건을 서로 구분하기 위해 부여하는 번호");
            entity.Property(e => e.AdminMemo).HasComment("관리자가 신고를 검토하며 남긴 판단 내용이나 처리 기록");
            entity.Property(e => e.AuctionId).HasComment("특정 경매를 신고한 경우 신고 대상 경매와 Auctions 테이블을 연결하는 번호");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("신고가 처음 접수된 날짜와 시간");
            entity.Property(e => e.Description).HasComment("문제가 발생한 상황을 신고자가 자세히 작성한 내용");
            entity.Property(e => e.EvidenceUrl).HasComment("신고 내용을 확인할 수 있는 사진이나 파일이 저장된 위치 또는 인터넷 주소");
            entity.Property(e => e.ItemId).HasComment("특정 상품을 신고한 경우 신고 대상 상품과 Items 테이블을 연결하는 번호");
            entity.Property(e => e.ProcessedAt).HasComment("관리자가 신고 처리 결과를 최종 확정한 날짜와 시간");
            entity.Property(e => e.ProcessedByUserId).HasComment("신고를 검토하고 처리한 관리자가 누구인지 Users 테이블과 연결하는 회원 번호");
            entity.Property(e => e.Reason).HasComment("신고자가 선택하거나 입력한 핵심 신고 사유");
            entity.Property(e => e.ReportStatus)
                .HasDefaultValue("Received")
                .HasComment("신고가 접수, 검토 중, 처리 완료 또는 기각 상태인지 나타내는 값");
            entity.Property(e => e.ReportType).HasComment("회원, 상품, 거래, 경매 등 무엇을 신고했는지 구분하는 값");
            entity.Property(e => e.ReporterId).HasComment("신고한 사람이 누구인지 Users 테이블과 연결하는 회원 번호");
            entity.Property(e => e.TargetUserId).HasComment("특정 회원을 신고한 경우 신고받은 회원과 연결하는 번호");
            entity.Property(e => e.TradeId).HasComment("특정 거래를 신고한 경우 신고 대상 거래와 Trades 테이블을 연결하는 번호");

            entity.HasOne(d => d.Auction).WithMany(p => p.Reports).HasConstraintName("FK_Reports_Auctions");

            entity.HasOne(d => d.Item).WithMany(p => p.Reports).HasConstraintName("FK_Reports_Items");

            entity.HasOne(d => d.ProcessedByUser).WithMany(p => p.ReportProcessedByUsers).HasConstraintName("FK_Reports_ProcessedByUser");

            entity.HasOne(d => d.Reporter).WithMany(p => p.ReportReporters)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Reports_Reporter");

            entity.HasOne(d => d.TargetUser).WithMany(p => p.ReportTargetUsers).HasConstraintName("FK_Reports_TargetUser");

            entity.HasOne(d => d.Trade).WithMany(p => p.Reports).HasConstraintName("FK_Reports_Trades");
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.Property(e => e.ReviewId).HasComment("각 거래 후기를 서로 구분하기 위해 부여하는 번호");
            entity.Property(e => e.Content).HasComment("거래를 진행한 경험과 상대방에 대해 작성한 후기 내용");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("후기가 처음 작성된 날짜와 시간");
            entity.Property(e => e.IsVisible)
                .HasDefaultValue(true)
                .HasComment("이 후기를 다른 이용자에게 공개할지 여부(1: 공개, 0: 숨김)");
            entity.Property(e => e.IsRecommended)
                .HasDefaultValue(false)
                .HasComment("거래 상대방 추천 여부");
            entity.Property(e => e.Rating).HasComment("거래 상대방에게 준 점수");
            entity.Property(e => e.TargetUserId).HasComment("후기로 평가받는 상대방이 누구인지 Users 테이블과 연결하는 회원 번호");
            entity.Property(e => e.TradeId).HasComment("어느 거래에 대한 후기인지 Trades 테이블과 연결하는 거래 번호");
            entity.Property(e => e.UpdatedAt).HasComment("후기 내용이 마지막으로 변경된 날짜와 시간");
            entity.Property(e => e.WriterId).HasComment("후기를 작성한 사람이 누구인지 Users 테이블과 연결하는 회원 번호");

            entity.HasOne(d => d.TargetUser).WithMany(p => p.ReviewTargetUsers)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Reviews_TargetUser");

            entity.HasOne(d => d.Trade).WithMany(p => p.Reviews)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Reviews_Trades");

            entity.HasOne(d => d.Writer).WithMany(p => p.ReviewWriters)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Reviews_Writer");
        });

        modelBuilder.Entity<Server>(entity =>
        {
            entity.Property(e => e.ServerId).HasComment("각 게임 서버를 서로 구분하기 위해 부여하는 번호");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("서버 정보가 처음 등록된 날짜와 시간");
            entity.Property(e => e.GameId).HasComment("이 서버가 어느 게임에 속하는지 Games 테이블과 연결하는 게임 번호");
            entity.Property(e => e.IsActive)
                .HasDefaultValue(true)
                .HasComment("상품 등록 시 이 서버를 선택할 수 있는지 여부");
            entity.Property(e => e.ServerName).HasComment("게임 안에서 실제로 사용하는 서버 이름");

            entity.HasOne(d => d.Game).WithMany(p => p.Servers)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Servers_Games");
        });

        modelBuilder.Entity<SupportInquiry>(entity =>
        {
            entity.HasKey(e => e.InquiryId)
                .HasName("PK_SupportInquiries");

            entity.Property(e => e.Category)
                .HasMaxLength(50);

            entity.Property(e => e.Title)
                .HasMaxLength(200);

            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Received");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())");

            entity.HasOne(d => d.User)
                .WithMany(p => p.SupportInquiries)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_SupportInquiries_Users");

            entity.HasOne(d => d.AnsweredByUser)
                .WithMany(p => p.AnsweredSupportInquiries)
                .HasForeignKey(d => d.AnsweredByUserId)
                .OnDelete(DeleteBehavior.NoAction)
                .HasConstraintName("FK_SupportInquiries_AnsweredByUser");
        });

        modelBuilder.Entity<Trade>(entity =>
        {
            entity.HasIndex(e => e.AuctionId, "UX_Trades_AuctionId")
                .IsUnique()
                .HasFilter("([AuctionId] IS NOT NULL)");

            entity.Property(e => e.TradeId).HasComment("각 실제 거래를 서로 구분하기 위해 부여하는 거래 번호");
            entity.Property(e => e.AcceptedAt).HasComment("판매자가 거래 요청을 수락한 날짜와 시간이며 아직 수락 전이면 비워둠");
            entity.Property(e => e.AuctionId).HasComment("경매 낙찰로 시작된 거래일 때 원래 경매와 연결하는 번호이며 일반 거래이면 비워둠");
            entity.Property(e => e.BuyerId).HasComment("상품을 구매하는 사람이 누구인지 Users 테이블과 연결하는 회원 번호");
            entity.Property(e => e.CancelReason).HasComment("거래가 취소되거나 실패한 구체적인 이유");
            entity.Property(e => e.CancelledAt).HasComment("거래가 취소되거나 실패 처리된 날짜와 시간");
            entity.Property(e => e.CompletedAt).HasComment("구매자가 전달을 확인해 거래가 최종 완료된 날짜와 시간");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("거래 정보 한 건이 처음 생성된 날짜와 시간");
            entity.Property(e => e.DeliveredAt).HasComment("판매자가 게임 아이템 전달을 완료했다고 처리한 날짜와 시간");
            entity.Property(e => e.ItemId).HasComment("어떤 상품을 거래하는지 Items 테이블과 연결하는 상품 번호");
            entity.Property(e => e.PurchaseDeadlineAt).HasComment("낙찰자나 구매자가 결제 또는 구매 절차를 끝내야 하는 마지막 날짜와 시간");
            entity.Property(e => e.RequestedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("구매자가 판매자에게 거래를 요청한 날짜와 시간");
            entity.Property(e => e.SellerId).HasComment("상품을 판매하는 사람이 누구인지 Users 테이블과 연결하는 회원 번호");
            entity.Property(e => e.TradeAmount).HasComment("구매자와 판매자 사이에 최종 확정된 거래금액");
            entity.Property(e => e.TradeStatus)
                .HasDefaultValue("Requested")
                .HasComment("거래 요청, 판매자 수락, 전달 중, 구매확정 대기, 완료, 취소 등 현재 진행 단계");
            entity.Property(e => e.TradeType).HasComment("정가 상품의 일반 거래인지 경매 낙찰 거래인지 구분하는 값");
            entity.Property(e => e.UpdatedAt).HasComment("거래 정보나 진행 상태가 마지막으로 변경된 날짜와 시간");

            entity.HasOne(d => d.Auction).WithOne(p => p.Trade).HasConstraintName("FK_Trades_Auctions");

            entity.HasOne(d => d.Buyer).WithMany(p => p.TradeBuyers)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Trades_Buyer");

            entity.HasOne(d => d.Item).WithMany(p => p.Trades)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Trades_Items");

            entity.HasOne(d => d.Seller).WithMany(p => p.TradeSellers)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Trades_Seller");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(e => e.UserId).HasComment("각 회원을 서로 구분하기 위해 부여하는 회원 번호");
            entity.Property(e => e.AvailablePointBalance).HasComment("현재 회원이 경매 보증금 등에 바로 사용할 수 있는 포인트");
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())")
                .HasComment("회원 가입이 완료된 날짜와 시간");
            entity.Property(e => e.Email).HasComment("회원이 로그인하고 안내 메일을 받을 때 사용하는 이메일 주소");
            entity.Property(e => e.FrozenPointBalance).HasComment("경매 참가 보증금으로 묶여 있어 현재 사용할 수 없는 포인트");
            entity.Property(e => e.LastLoginAt).HasComment("회원이 가장 최근에 로그인한 날짜와 시간");
            entity.Property(e => e.MerchantGradeId).HasComment("회원에게 적용된 상인 등급을 MerchantGrades 테이블과 연결하는 번호");
            entity.Property(e => e.Nickname).HasComment("다른 이용자에게 표시되는 회원의 활동 이름");
            entity.Property(e => e.PasswordHash).HasComment("실제 비밀번호를 그대로 저장하지 않고 안전하게 변환해 저장한 값");
            entity.Property(e => e.PhoneNumber).HasComment("본인 확인이나 연락에 사용하는 회원의 휴대전화 번호");
            entity.Property(e => e.ProfileImageUrl).HasComment("회원 프로필 사진이 저장된 위치 또는 인터넷 주소");
            entity.Property(e => e.Role)
                .HasDefaultValue("User")
                .HasComment("일반 회원인지 관리자인지 구분하는 권한 값(User: 일반 회원, Admin: 관리자)");
            entity.Property(e => e.TrustScore).HasComment("거래 결과와 후기 등을 바탕으로 계산한 회원의 신뢰도 점수");
            entity.Property(e => e.UpdatedAt).HasComment("회원 정보가 마지막으로 변경된 날짜와 시간");
            entity.Property(e => e.UserStatus)
                .HasDefaultValue("Active")
                .HasComment("회원이 정상 이용 중인지, 이용 정지 또는 탈퇴 상태인지 나타내는 값");
            entity.Property(e => e.WithdrawnAt).HasComment("회원 탈퇴가 처리된 날짜와 시간이며 탈퇴하지 않았으면 비워둠");

            entity.HasOne(d => d.MerchantGrade).WithMany(p => p.Users).HasConstraintName("FK_Users_MerchantGrades");
        });

        modelBuilder.Entity<UserVerification>(entity =>
        {
            entity.HasKey(e => e.VerificationId)
                .HasName("PK_UserVerifications");

            entity.HasIndex(e => new { e.UserId, e.VerificationType })
                .IsUnique()
                .HasDatabaseName("UQ_UserVerifications_User_Type");

            entity.Property(e => e.VerificationId)
                .ValueGeneratedOnAdd();

            entity.Property(e => e.VerificationType)
                .HasMaxLength(30);

            entity.Property(e => e.VerificationCode)
                .HasMaxLength(6);

            entity.Property(e => e.IsVerified)
                .HasDefaultValue(false);

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(sysdatetime())");

            entity.HasOne<User>()
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserVerifications_Users");
        });

        modelBuilder.Entity<TradeDifficultyRule>(entity =>
        {
            entity.HasKey(e => e.RuleId);

            entity.HasIndex(e => new { e.GameId, e.LevelOrder })
                .IsUnique();

            entity.Property(e => e.DifficultyName)
                .HasMaxLength(20);

            entity.Property(e => e.CreatedAt)
                .HasPrecision(0);

            entity.HasOne<Game>()
                .WithMany()
                .HasForeignKey(e => e.GameId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TradeDifficultyRules_Games");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
