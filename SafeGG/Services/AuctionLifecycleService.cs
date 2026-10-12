using System.Data;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.Models;

namespace SafeGG.Services
{
    /// <summary>
    /// 경매 시작 / 종료 / 낙찰 / 보증금 정산 / 경매거래 생성을 담당합니다.
    ///
    /// 일반 거래의 전달 완료 / 구매 확정 기능은 이 서비스에서 처리하지 않습니다.
    /// 해당 기능은 나중에 다른 작업본과 합쳐도 그대로 사용할 수 있습니다.
    /// </summary>
    public class AuctionLifecycleService
    {
        private readonly SafeGGDbContext _context;
        private readonly EmailService _emailService;
        private readonly ILogger<AuctionLifecycleService> _logger;

        public AuctionLifecycleService(
            SafeGGDbContext context,
            EmailService emailService,
            ILogger<AuctionLifecycleService> logger)
        {
            _context = context;
            _emailService = emailService;
            _logger = logger;
        }


        // =====================================================
        // 전체 경매 상태 동기화
        // =====================================================
        public async Task SyncAllAsync(
            CancellationToken cancellationToken = default)
        {
            DateTime now = DateTime.Now;


            // -------------------------------------------------
            // 1. 시작 시간이 된 경매 활성화
            // -------------------------------------------------
            var auctionsToActivate =
                await _context.Auctions
                    .Where(a =>
                        a.AuctionStatus == "Scheduled"
                        && a.StartAt <= now
                        && a.EndAt > now
                    )
                    .ToListAsync(cancellationToken);


            foreach (var auction in auctionsToActivate)
            {
                auction.AuctionStatus = "Active";
                auction.UpdatedAt = now;
            }


            if (auctionsToActivate.Count > 0)
            {
                await _context.SaveChangesAsync(
                    cancellationToken
                );
            }


            // -------------------------------------------------
            // 2. 종료 시간이 지난 경매 마감
            // -------------------------------------------------
            var expiredAuctionIds =
                await _context.Auctions
                    .Where(a =>
                        (
                            a.AuctionStatus == "Scheduled"
                            || a.AuctionStatus == "Active"
                        )
                        && a.EndAt <= now
                    )
                    .Select(a => a.AuctionId)
                    .ToListAsync(cancellationToken);


            foreach (long auctionId in expiredAuctionIds)
            {
                await CompleteAuctionAsync(
                    auctionId,
                    cancellationToken
                );
            }


            // -------------------------------------------------
            // 3. 이후 거래가 최종 완료된 낙찰자의 보증금 반환
            // -------------------------------------------------
            // 일반거래 완료 기능을 나중에 합쳤을 때
            // TradeStatus가 Completed가 되면 자동으로 처리된다.
            await ReturnCompletedWinnerDepositsAsync(
                cancellationToken
            );
        }


        // =====================================================
        // 특정 경매 상태 동기화
        // 상세 / 입찰 페이지 진입 시 즉시 반영
        // =====================================================
        public async Task SyncAuctionAsync(
            long auctionId,
            CancellationToken cancellationToken = default)
        {
            var auction =
                await _context.Auctions
                    .FirstOrDefaultAsync(
                        a => a.AuctionId == auctionId,
                        cancellationToken
                    );


            if (auction == null)
            {
                return;
            }


            DateTime now = DateTime.Now;


            if (auction.AuctionStatus == "Scheduled"
                && auction.StartAt <= now
                && auction.EndAt > now)
            {
                auction.AuctionStatus = "Active";
                auction.UpdatedAt = now;

                await _context.SaveChangesAsync(
                    cancellationToken
                );
            }


            if ((auction.AuctionStatus == "Scheduled"
                 || auction.AuctionStatus == "Active")
                && auction.EndAt <= now)
            {
                await CompleteAuctionAsync(
                    auctionId,
                    cancellationToken
                );
            }
        }


        // =====================================================
        // 경매 마감 / 낙찰 처리
        // =====================================================
        public async Task CompleteAuctionAsync(
            long auctionId,
            CancellationToken cancellationToken = default)
        {
            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable,
                        cancellationToken
                    );


            try
            {
                var auction =
                    await _context.Auctions
                        .Include(a => a.Item)
                        .FirstOrDefaultAsync(
                            a => a.AuctionId == auctionId,
                            cancellationToken
                        );


                if (auction == null)
                {
                    await transaction.RollbackAsync(
                        cancellationToken
                    );

                    return;
                }


                // 이미 종료 / 취소된 경매는 중복 처리하지 않음
                if (auction.AuctionStatus == "Completed"
                    || auction.AuctionStatus == "Cancelled")
                {
                    await transaction.CommitAsync(
                        cancellationToken
                    );

                    return;
                }


                DateTime now = DateTime.Now;


                // 아직 종료 시간이 아니면 상태만 필요 시 Active로 변경
                if (auction.EndAt > now)
                {
                    if (auction.AuctionStatus == "Scheduled"
                        && auction.StartAt <= now)
                    {
                        auction.AuctionStatus = "Active";
                        auction.UpdatedAt = now;

                        await _context.SaveChangesAsync(
                            cancellationToken
                        );
                    }


                    await transaction.CommitAsync(
                        cancellationToken
                    );

                    return;
                }


                // -------------------------------------------------
                // 최고 입찰 조회
                // -------------------------------------------------
                var winningBid =
                    await _context.AuctionBids
                        .Where(b =>
                            b.AuctionId == auctionId
                        )
                        .OrderByDescending(b =>
                            b.BidAmount
                        )
                        .ThenBy(b =>
                            b.CreatedAt
                        )
                        .ThenBy(b =>
                            b.BidId
                        )
                        .FirstOrDefaultAsync(
                            cancellationToken
                        );


                // 참가자 + 사용자 포인트 정보
                var participants =
                    await _context.AuctionParticipants
                        .Include(p => p.User)
                        .Where(p =>
                            p.AuctionId == auctionId
                        )
                        .ToListAsync(
                            cancellationToken
                        );


                // =================================================
                // 유찰 처리
                // 입찰이 하나도 없는 경우
                // =================================================
                if (winningBid == null)
                {
                    foreach (var participant in participants)
                    {
                        ReturnFrozenDeposit(
                            participant,
                            now,
                            $"경매 #{auctionId} 유찰 보증금 반환"
                        );
                    }


                    auction.WinnerId = null;
                    auction.FinalPrice = null;

                    auction.AuctionStatus = "Completed";
                    auction.CompletedAt = now;
                    auction.UpdatedAt = now;


                    if (auction.Item != null)
                    {
                        // 경매가 끝났지만 낙찰자가 없는 상품
                        auction.Item.ItemStatus = "Cancelled";
                        auction.Item.UpdatedAt = now;
                    }


                    await _context.SaveChangesAsync(
                        cancellationToken
                    );

                    await transaction.CommitAsync(
                        cancellationToken
                    );

                    // DB 처리가 정상 완료된 뒤 참가자에게 유찰 안내 메일 전송
                    await SendAuctionResultEmailsAsync(
                        auction,
                        participants,
                        winnerId: null,
                        finalPrice: null,
                        isFailedAuction: true,
                        cancellationToken: cancellationToken
                    );

                    return;
                }


                // =================================================
                // 낙찰자 참가정보 확인
                // =================================================
                var winnerParticipant =
                    participants.FirstOrDefault(p =>
                        p.ParticipationId
                        == winningBid.ParticipationId
                    );


                if (winnerParticipant == null)
                {
                    throw new InvalidOperationException(
                        "최고 입찰자의 경매 참가 정보를 찾을 수 없습니다."
                    );
                }


                long winnerId =
                    winnerParticipant.UserId;

                long finalPrice =
                    winningBid.BidAmount;


                // =================================================
                // 경매 결과 저장
                // =================================================
                auction.WinnerId = winnerId;
                auction.FinalPrice = finalPrice;

                auction.AuctionStatus = "Completed";
                auction.CompletedAt = now;
                auction.UpdatedAt = now;


                // =================================================
                // 패찰자 보증금 반환
                // =================================================
                foreach (var participant in participants)
                {
                    if (participant.ParticipationId
                        == winnerParticipant.ParticipationId)
                    {
                        // 낙찰자 보증금은 거래 완료까지 유지
                        continue;
                    }


                    ReturnFrozenDeposit(
                        participant,
                        now,
                        $"경매 #{auctionId} 패찰 보증금 반환"
                    );
                }


                // =================================================
                // 상품 상태 변경
                // =================================================
                if (auction.Item != null)
                {
                    auction.Item.ItemStatus = "Trading";
                    auction.Item.UpdatedAt = now;
                }


                // =================================================
                // 경매 거래 생성
                // =================================================
                bool tradeExists =
                    await _context.Trades
                        .AnyAsync(
                            t =>
                                t.AuctionId == auctionId,
                            cancellationToken
                        );


                if (!tradeExists && auction.Item != null)
                {
                    var trade =
                        new Trade
                        {
                            ItemId =
                                auction.ItemId,

                            AuctionId =
                                auction.AuctionId,

                            BuyerId =
                                winnerId,

                            SellerId =
                                auction.Item.SellerId,

                            TradeType =
                                "Auction",

                            TradeAmount =
                                finalPrice,

                            /*
                             * 경매는 판매자가 이미 경매 판매에 동의한 상태이므로
                             * 낙찰과 동시에 거래 성립 상태로 시작한다.
                             *
                             * 이후 판매자 전달 완료 / 구매자 최종확정 기능을
                             * 다른 작업본과 합치면 그대로 이어서 사용할 수 있다.
                             */
                            TradeStatus =
                                "Accepted",

                            RequestedAt =
                                now,

                            AcceptedAt =
                                now,

                            PurchaseDeadlineAt =
                                now.AddDays(1),

                            CreatedAt =
                                now,

                            UpdatedAt =
                                now
                        };


                    _context.Trades.Add(
                        trade
                    );
                }


                await _context.SaveChangesAsync(
                    cancellationToken
                );

                await transaction.CommitAsync(
                    cancellationToken
                );

                // 경매/거래 DB 처리가 정상 완료된 뒤 참가자에게 결과 메일 전송
                await SendAuctionResultEmailsAsync(
                    auction,
                    participants,
                    winnerId,
                    finalPrice,
                    isFailedAuction: false,
                    cancellationToken: cancellationToken
                );
            }
            catch
            {
                await transaction.RollbackAsync(
                    cancellationToken
                );

                throw;
            }
        }


        // =====================================================
        // 경매 종료 결과 이메일 전송
        // =====================================================
        // 메일 전송 실패가 경매 종료/정산 자체를 되돌리지 않도록
        // 반드시 DB transaction commit 이후에 호출한다.
        // 참가자별 전송 실패도 각각 로그만 남기고 다음 참가자 메일을 계속 보낸다.
        private async Task SendAuctionResultEmailsAsync(
            Auction auction,
            IReadOnlyCollection<AuctionParticipant> participants,
            long? winnerId,
            long? finalPrice,
            bool isFailedAuction,
            CancellationToken cancellationToken)
        {
            if (participants.Count == 0)
            {
                return;
            }

            string itemName =
                auction.Item?.ItemName
                ?? $"경매 #{auction.AuctionId}";

            foreach (var participant in participants)
            {
                // 탈퇴/삭제 등으로 사용자 정보가 비정상인 경우 건너뜀
                if (participant.User == null
                    || string.IsNullOrWhiteSpace(participant.User.Email))
                {
                    continue;
                }

                bool isWinner =
                    winnerId.HasValue
                    && participant.UserId == winnerId.Value;

                try
                {
                    await _emailService.SendAuctionResultEmailAsync(
                        participant.User.Email,
                        participant.User.Nickname,
                        itemName,
                        auction.AuctionId,
                        isWinner,
                        isFailedAuction,
                        finalPrice,
                        cancellationToken
                    );
                }
                catch (OperationCanceledException ex)
                    when (cancellationToken.IsCancellationRequested)
                {
                    _logger.LogWarning(
                        ex,
                        "경매 #{AuctionId} 결과 이메일 전송이 서버 종료로 중단되었습니다.",
                        auction.AuctionId
                    );

                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "경매 #{AuctionId} 결과 이메일 전송 실패. UserId={UserId}, Email={Email}",
                        auction.AuctionId,
                        participant.UserId,
                        participant.User.Email
                    );
                }
            }
        }


        // =====================================================
        // 거래가 완료된 경매 낙찰자의 보증금 자동 반환
        // =====================================================
        // 이 로직 덕분에 일반 거래 완료 기능이 나중에 합쳐져
        // TradeStatus = Completed가 되기만 하면,
        // 기존 TradesController를 다시 수정하지 않아도 된다.
        // =====================================================
        private async Task ReturnCompletedWinnerDepositsAsync(
            CancellationToken cancellationToken)
        {
            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable,
                        cancellationToken
                    );


            try
            {
                var participants =
                    await _context.AuctionParticipants
                        .Include(p => p.User)
                        .Include(p => p.Auction)
                            .ThenInclude(a => a.Trade)
                        .Where(p =>
                            p.DepositStatus == "Frozen"
                            && p.Auction.WinnerId == p.UserId
                            && p.Auction.Trade != null
                            && p.Auction.Trade.TradeStatus == "Completed"
                        )
                        .ToListAsync(
                            cancellationToken
                        );


                if (participants.Count == 0)
                {
                    await transaction.CommitAsync(
                        cancellationToken
                    );

                    return;
                }


                DateTime now = DateTime.Now;


                foreach (var participant in participants)
                {
                    ReturnFrozenDeposit(
                        participant,
                        now,
                        $"경매 #{participant.AuctionId} 낙찰 거래 완료 보증금 반환"
                    );
                }


                await _context.SaveChangesAsync(
                    cancellationToken
                );

                await transaction.CommitAsync(
                    cancellationToken
                );
            }
            catch
            {
                await transaction.RollbackAsync(
                    cancellationToken
                );

                throw;
            }
        }


        // =====================================================
        // 보증금 반환 공통 처리
        // =====================================================
        private void ReturnFrozenDeposit(
            AuctionParticipant participant,
            DateTime now,
            string description)
        {
            // 이미 반환 / 몰수된 보증금이면 중복 처리하지 않음
            if (participant.DepositStatus != "Frozen")
            {
                return;
            }


            long amount =
                participant.DepositAmount;


            if (amount <= 0)
            {
                participant.DepositStatus = "Returned";
                participant.ReturnedAt = now;

                return;
            }


            User user =
                participant.User;


            if (user.FrozenPointBalance < amount)
            {
                throw new InvalidOperationException(
                    $"회원 #{user.UserId}의 동결 포인트가 "
                    + "경매 보증금보다 적습니다."
                );
            }


            // 동결 포인트 → 사용 가능 포인트
            user.FrozenPointBalance -= amount;
            user.AvailablePointBalance += amount;
            user.UpdatedAt = now;


            participant.DepositStatus = "Returned";
            participant.ReturnedAt = now;


            var pointTransaction =
                new PointTransaction
                {
                    UserId =
                        user.UserId,

                    PointChargeOrderId =
                        null,

                    ParticipationId =
                        participant.ParticipationId,

                    TransactionType =
                        "Return",

                    AvailablePointChange =
                        amount,

                    FrozenPointChange =
                        -amount,

                    AvailableBalanceAfter =
                        user.AvailablePointBalance,

                    FrozenBalanceAfter =
                        user.FrozenPointBalance,

                    Description =
                        description,

                    CreatedAt =
                        now
                };


            _context.PointTransactions.Add(
                pointTransaction
            );
        }
    }
}
