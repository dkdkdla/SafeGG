using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.Models;
using SafeGG.Services;
using SafeGG.ViewModels;

namespace SafeGG.Controllers
{
    public class AuctionsController : Controller
    {
        private readonly SafeGGDbContext _context;
        private readonly AuctionLifecycleService _auctionLifecycleService;

        // 마감 임박 자동 연장 정책
        // 남은 시간이 10분 이하인 상태에서 정상 입찰이 들어오면
        // DB의 EndAt 자체를 10분 연장한다.
        private const int AutoExtendThresholdMinutes = 10;
        private const int AutoExtendMinutes = 10;

        public AuctionsController(
            SafeGGDbContext context,
            AuctionLifecycleService auctionLifecycleService)
        {
            _context = context;
            _auctionLifecycleService = auctionLifecycleService;
        }


        // =====================================================
        // 현재 로그인 사용자 ID
        // =====================================================
        private long? GetCurrentUserId()
        {
            string? userIdValue =
                User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? User.FindFirst("UserId")?.Value;

            if (long.TryParse(userIdValue, out long userId))
            {
                return userId;
            }

            return null;
        }


        // =====================================================
        // 경매 목록
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Index(
            string? keyword,
            string? status,
            string sort = "newest",
            string view = "card")
        {
            status = status switch
            {
                "Scheduled" => "Scheduled",
                "Active" => "Active",
                "Completed" => "Completed",
                "Successful" => "Successful",
                "Failed" => "Failed",
                "Cancelled" => "Cancelled",
                _ => ""
            };
            sort = sort switch
            {
                "endingSoon" => "endingSoon",
                "priceAsc" => "priceAsc",
                "priceDesc" => "priceDesc",
                "trustDesc" => "trustDesc",
                "mostBids" => "mostBids",
                _ => "newest"
            };
            view = view == "list" ? "list" : "card";

            /*
             * 페이지에 들어왔을 때 한 번 더 상태를 동기화한다.
             * BackgroundService가 30초마다 처리하지만,
             * 사용자가 페이지를 여는 순간에도 최신 상태를 보여주기 위함.
             */
            await _auctionLifecycleService
                .SyncAllAsync();


            var query = _context.Auctions
                .AsNoTracking()

                .Include(a => a.Item)
                    .ThenInclude(i => i.Game)

                .Include(a => a.Item)
                    .ThenInclude(i => i.Category)

                .Include(a => a.Item)
                    .ThenInclude(i => i.Server)

                .Include(a => a.Item)
                    .ThenInclude(i => i.Seller)
                        .ThenInclude(s => s.MerchantGrade)

                // 삭제한 경매 상품은 목록에서 제외
                .Where(a =>
                    a.Item.DeletedAt == null
                );

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string searchKeyword = keyword.Trim();
                query = query.Where(a =>
                    a.Item.ItemName.Contains(searchKeyword) ||
                    a.Item.Game.GameName.Contains(searchKeyword));
            }

            if (!string.IsNullOrEmpty(status))
            {
                query = query.Where(a => a.AuctionStatus == status);
            }

            query = sort switch
            {
                "endingSoon" => query
                    .OrderBy(a => a.AuctionStatus == "Active" ? 0 : 1)
                    .ThenBy(a => a.EndAt),
                "priceAsc" => query.OrderBy(a =>
                    _context.AuctionBids
                        .Where(b => b.AuctionId == a.AuctionId)
                        .Select(b => (long?)b.BidAmount)
                        .Max() ?? a.StartPrice),
                "priceDesc" => query.OrderByDescending(a =>
                    _context.AuctionBids
                        .Where(b => b.AuctionId == a.AuctionId)
                        .Select(b => (long?)b.BidAmount)
                        .Max() ?? a.StartPrice),
                "trustDesc" => query
                    .OrderByDescending(a => a.Item.Seller.TrustScore)
                    .ThenByDescending(a => a.CreatedAt),
                "mostBids" => query.OrderByDescending(a =>
                    _context.AuctionBids.Count(b =>
                        b.AuctionId == a.AuctionId)),
                _ => query.OrderByDescending(a => a.CreatedAt)
            };

            var auctions = await query.ToListAsync();

            var auctionIds = auctions.Select(a => a.AuctionId).ToList();
            ViewBag.CurrentBids = auctionIds.Count == 0
                ? new Dictionary<long, long>()
                : await _context.AuctionBids
                    .AsNoTracking()
                    .Where(b => auctionIds.Contains(b.AuctionId))
                    .GroupBy(b => b.AuctionId)
                    .Select(g => new
                    {
                        AuctionId = g.Key,
                        CurrentBid = g.Max(b => b.BidAmount)
                    })
                    .ToDictionaryAsync(x => x.AuctionId, x => x.CurrentBid);

            ViewBag.Keyword = keyword?.Trim() ?? "";
            ViewBag.Status = status ?? "";
            ViewBag.Sort = sort;
            ViewBag.ViewMode = view;
            ViewBag.StatusOptions = new List<SelectListItem>
            {
                new("전체 상태", "", string.IsNullOrEmpty(status)),
                new("진행 예정", "Scheduled", status == "Scheduled"),
                new("진행 중", "Active", status == "Active"),
                new("종료", "Completed", status == "Completed"),
                new("낙찰", "Successful", status == "Successful"),
                new("유찰", "Failed", status == "Failed"),
                new("취소", "Cancelled", status == "Cancelled")
            };
            ViewBag.SortOptions = new List<SelectListItem>
            {
                new("최신 등록순", "newest", sort == "newest"),
                new("마감 임박순", "endingSoon", sort == "endingSoon"),
                new("현재가 낮은순", "priceAsc", sort == "priceAsc"),
                new("현재가 높은순", "priceDesc", sort == "priceDesc"),
                new("판매자 신뢰도순", "trustDesc", sort == "trustDesc"),
                new("입찰 많은순", "mostBids", sort == "mostBids")
            };
            ViewBag.ViewOptions = new List<SelectListItem>
            {
                new("카드형", "card", view == "card"),
                new("목록형", "list", view == "list")
            };


            return View(auctions);
        }


        // =====================================================
        // 경매 상세
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Details(long id)
        {
            // 시작 / 종료 시간이 지났다면 즉시 상태 반영
            await _auctionLifecycleService
                .SyncAuctionAsync(id);


            var auction = await _context.Auctions

                .Include(a => a.Item)
                    .ThenInclude(i => i.Game)

                .Include(a => a.Item)
                    .ThenInclude(i => i.Server)

                .Include(a => a.Item)
                    .ThenInclude(i => i.Category)

                .Include(a => a.Item)
                    .ThenInclude(i => i.Seller)

                .Include(a => a.Winner)

                .FirstOrDefaultAsync(a =>
                    a.AuctionId == id
                );


            if (auction == null)
            {
                return NotFound();
            }


            // 현재 최고 입찰가
            var highestBid = await _context.AuctionBids

                .Where(b =>
                    b.AuctionId == id
                )

                .OrderByDescending(b =>
                    b.BidAmount
                )

                .Select(b =>
                    (long?)b.BidAmount
                )

                .FirstOrDefaultAsync();


            // 총 입찰 횟수
            var bidCount = await _context.AuctionBids

                .CountAsync(b =>
                    b.AuctionId == id
                );


            ViewBag.CurrentBid =
                highestBid ?? auction.StartPrice;

            ViewBag.BidCount =
                bidCount;

            var bidLogs = await GetBidLogsAsync(id);

            ViewBag.BidLogs = bidLogs;
            ViewBag.LastBidId = bidLogs.Count == 0
                ? 0L
                : bidLogs.Max(b => b.BidId);


            long? currentUserId =
                GetCurrentUserId();


            ViewBag.IsOwner =
                currentUserId.HasValue
                &&
                auction.Item.SellerId
                    == currentUserId.Value;


            ViewBag.HasBid =
                bidCount > 0;


            return View(auction);
        }


        // =====================================================
        // 입찰 화면
        // =====================================================
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Bid(long id)
        {
            // 입찰 화면 진입 직전에 경매 상태 갱신
            await _auctionLifecycleService
                .SyncAuctionAsync(id);


            long? currentUserId =
                GetCurrentUserId();


            if (currentUserId == null)
            {
                return Challenge();
            }


            var auction = await _context.Auctions

                .Include(a => a.Item)
                    .ThenInclude(i => i.Game)

                .Include(a => a.Item)
                    .ThenInclude(i => i.Seller)

                .FirstOrDefaultAsync(a =>
                    a.AuctionId == id
                );


            if (auction == null)
            {
                return NotFound();
            }


            // -------------------------------------------------
            // 본인이 등록한 상품에는 입찰 불가
            // -------------------------------------------------
            if (auction.Item.SellerId == currentUserId.Value)
            {
                TempData["AuctionError"] =
                    "본인이 등록한 상품에는 입찰할 수 없습니다.";

                return RedirectToAction(
                    nameof(Details),
                    new { id }
                );
            }


            DateTime now =
                DateTime.Now;


            // -------------------------------------------------
            // 경매 상태 확인
            // -------------------------------------------------
            if (auction.AuctionStatus != "Active")
            {
                TempData["AuctionError"] =
                    "현재 진행 중인 경매가 아닙니다.";

                return RedirectToAction(
                    nameof(Details),
                    new { id }
                );
            }


            // -------------------------------------------------
            // 경매 시간 확인
            // -------------------------------------------------
            if (now < auction.StartAt)
            {
                TempData["AuctionError"] =
                    "아직 경매가 시작되지 않았습니다.";

                return RedirectToAction(
                    nameof(Details),
                    new { id }
                );
            }


            if (now >= auction.EndAt)
            {
                TempData["AuctionError"] =
                    "이미 종료된 경매입니다.";

                return RedirectToAction(
                    nameof(Details),
                    new { id }
                );
            }


            // -------------------------------------------------
            // 현재 최고가
            // -------------------------------------------------
            var highestBid = await _context.AuctionBids

                .Where(b =>
                    b.AuctionId == id
                )

                .OrderByDescending(b =>
                    b.BidAmount
                )

                .Select(b =>
                    (long?)b.BidAmount
                )

                .FirstOrDefaultAsync();


            long currentBid =
                highestBid ?? auction.StartPrice;


            long minimumBid =
                checked(
                    currentBid
                    + auction.MinimumBidUnit
                );


            ViewBag.CurrentBid =
                currentBid;

            ViewBag.MinimumBid =
                minimumBid;

            ViewBag.BidLogs = await GetBidLogsAsync(id);


            // -------------------------------------------------
            // 사용자 포인트
            // -------------------------------------------------
            var user = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u =>
                    u.UserId == currentUserId.Value
                );


            if (user == null)
            {
                return Challenge();
            }


            ViewBag.AvailablePoint =
                user.AvailablePointBalance;


            // -------------------------------------------------
            // 이미 참가 중인지
            // -------------------------------------------------
            var participant =
                await _context.AuctionParticipants

                    .AsNoTracking()

                    .FirstOrDefaultAsync(p =>
                        p.AuctionId == id
                        &&
                        p.UserId == currentUserId.Value
                    );


            ViewBag.IsParticipant =
                participant != null;


            return View(auction);
        }


        // =====================================================
        // 경매 상세 화면 자동 갱신용 상태 조회
        // 상세 페이지에서만 호출하며, 새 입찰이 있을 때에만
        // 추가된 입찰 기록을 함께 반환한다.
        // =====================================================
        [HttpGet]
        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public async Task<IActionResult> LiveState(
            long id,
            long knownLastBidId = 0)
        {
            knownLastBidId = Math.Max(0, knownLastBidId);

            var auction = await _context.Auctions
                .AsNoTracking()
                .Where(a => a.AuctionId == id)
                .Select(a => new
                {
                    a.AuctionId,
                    a.StartPrice,
                    a.EndAt,
                    a.AuctionStatus
                })
                .FirstOrDefaultAsync();

            if (auction == null)
            {
                return NotFound();
            }

            var bidSummary = await _context.AuctionBids
                .AsNoTracking()
                .Where(b => b.AuctionId == id)
                .GroupBy(b => b.AuctionId)
                .Select(g => new
                {
                    CurrentBid = g.Max(b => b.BidAmount),
                    BidCount = g.Count(),
                    LastBidId = g.Max(b => b.BidId)
                })
                .FirstOrDefaultAsync();

            long currentBid = bidSummary?.CurrentBid
                ?? auction.StartPrice;
            int bidCount = bidSummary?.BidCount ?? 0;
            long lastBidId = bidSummary?.LastBidId ?? 0L;
            bool hasNewBids = lastBidId > knownLastBidId;

            var newBids = new List<AuctionBidLogViewModel>();

            if (hasNewBids)
            {
                newBids = await _context.AuctionBids
                    .AsNoTracking()
                    .Where(b =>
                        b.AuctionId == id &&
                        b.BidId > knownLastBidId)
                    .OrderBy(b => b.BidId)
                    .Take(100)
                    .Select(b => new AuctionBidLogViewModel
                    {
                        BidId = b.BidId,
                        BidderNickname =
                            b.AuctionParticipant.User.Nickname,
                        BidAmount = b.BidAmount,
                        CreatedAt = b.CreatedAt
                    })
                    .ToListAsync();
            }

            long responseLastBidId = newBids.Count > 0
                ? newBids[^1].BidId
                : lastBidId;

            return Json(new
            {
                auctionId = auction.AuctionId,
                auctionStatus = auction.AuctionStatus,
                currentBid,
                bidCount,
                lastBidId = responseLastBidId,
                hasNewBids,
                endAt = auction.EndAt.ToString(
                    "yyyy-MM-ddTHH:mm:ss"),
                endAtText = auction.EndAt.ToString(
                    "yyyy-MM-dd HH:mm"),
                newBids = newBids.Select(b => new
                {
                    bidId = b.BidId,
                    bidderNickname = b.BidderNickname,
                    bidAmount = b.BidAmount,
                    createdAtText = b.CreatedAtText
                })
            });
        }


        // =====================================================
        // 입찰 기록
        // 최근 입찰이 위에 보이도록 시간 역순으로 조회한다.
        // =====================================================
        private async Task<List<AuctionBidLogViewModel>>
            GetBidLogsAsync(long auctionId)
        {
            return await _context.AuctionBids
                .AsNoTracking()
                .Where(b =>
                    b.AuctionId == auctionId
                )
                .OrderByDescending(b =>
                    b.CreatedAt
                )
                .ThenByDescending(b =>
                    b.BidId
                )
                .Select(b =>
                    new AuctionBidLogViewModel
                    {
                        BidId =
                            b.BidId,
                        BidderNickname =
                            b.AuctionParticipant.User.Nickname,
                        BidAmount =
                            b.BidAmount,
                        CreatedAt =
                            b.CreatedAt
                    }
                )
                .ToListAsync();
        }


        // =====================================================
        // 실제 입찰 처리
        // =====================================================
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Bid(
            long id,
            long bidAmount
        )
        {
            /*
             * 전송 직전에 종료 시간이 지났다면 먼저 마감 처리한다.
             * 이후 아래 Serializable 트랜잭션에서 한 번 더 상태/시간을 검사한다.
             */
            await _auctionLifecycleService
                .SyncAuctionAsync(id);


            long? currentUserId =
                GetCurrentUserId();


            if (currentUserId == null)
            {
                return Challenge();
            }


            /*
             * 동시에 여러 사용자가 입찰할 수 있으므로
             * 최고가 확인 → 참가자 생성 → 입찰 저장을
             * 하나의 DB 트랜잭션으로 처리한다.
             */
            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync(
                        IsolationLevel.Serializable
                    );


            try
            {
                // =================================================
                // 1. 경매 조회
                // =================================================
                var auction =
                    await _context.Auctions

                        .Include(a => a.Item)

                        .FirstOrDefaultAsync(a =>
                            a.AuctionId == id
                        );


                if (auction == null)
                {
                    await transaction.RollbackAsync();

                    return NotFound();
                }


                DateTime now =
                    DateTime.Now;


                // =================================================
                // 2. 상태 검사
                // =================================================
                if (auction.AuctionStatus != "Active")
                {
                    await transaction.RollbackAsync();

                    TempData["BidError"] =
                        "현재 입찰할 수 없는 경매입니다.";

                    return RedirectToAction(
                        nameof(Bid),
                        new { id }
                    );
                }


                // =================================================
                // 3. 경매 시작 시간 검사
                // =================================================
                if (now < auction.StartAt)
                {
                    await transaction.RollbackAsync();

                    TempData["BidError"] =
                        "아직 경매가 시작되지 않았습니다.";

                    return RedirectToAction(
                        nameof(Details),
                        new { id }
                    );
                }


                // =================================================
                // 4. 경매 종료 시간 검사
                // =================================================
                if (now >= auction.EndAt)
                {
                    await transaction.RollbackAsync();

                    TempData["BidError"] =
                        "이미 종료된 경매입니다.";

                    return RedirectToAction(
                        nameof(Details),
                        new { id }
                    );
                }


                // =================================================
                // 5. 자기 상품 입찰 방지
                // =================================================
                if (auction.Item.SellerId
                    == currentUserId.Value)
                {
                    await transaction.RollbackAsync();

                    TempData["BidError"] =
                        "본인이 등록한 상품에는 입찰할 수 없습니다.";

                    return RedirectToAction(
                        nameof(Details),
                        new { id }
                    );
                }


                // =================================================
                // 6. 현재 최고 입찰가 재조회
                // =================================================
                /*
                 * GET 화면에서 본 가격을 믿으면 안 된다.
                 *
                 * 사용자가 입찰 화면을 보고 있는 사이
                 * 다른 사람이 입찰했을 수 있기 때문이다.
                 */
                var highestBid =
                    await _context.AuctionBids

                        .Where(b =>
                            b.AuctionId == id
                        )

                        .OrderByDescending(b =>
                            b.BidAmount
                        )

                        .Select(b =>
                            (long?)b.BidAmount
                        )

                        .FirstOrDefaultAsync();


                long currentBid =
                    highestBid ?? auction.StartPrice;


                long minimumBid =
                    checked(
                        currentBid
                        + auction.MinimumBidUnit
                    );


                // =================================================
                // 7. 입찰금액 검사
                // =================================================
                if (bidAmount < minimumBid)
                {
                    await transaction.RollbackAsync();

                    TempData["BidError"] =
                        $"현재 최소 입찰금액은 " +
                        $"{minimumBid:N0}원입니다.";

                    return RedirectToAction(
                        nameof(Bid),
                        new { id }
                    );
                }


                if (bidAmount <= 0)
                {
                    await transaction.RollbackAsync();

                    TempData["BidError"] =
                        "올바른 입찰 금액을 입력해주세요.";

                    return RedirectToAction(
                        nameof(Bid),
                        new { id }
                    );
                }


                // =================================================
                // 8. 사용자 조회
                // =================================================
                var user =
                    await _context.Users

                        .FirstOrDefaultAsync(u =>
                            u.UserId
                            == currentUserId.Value
                        );


                if (user == null)
                {
                    await transaction.RollbackAsync();

                    return Challenge();
                }


                // =================================================
                // 9. 경매 참가자 조회
                // =================================================
                var participant =
                    await _context.AuctionParticipants

                        .FirstOrDefaultAsync(p =>
                            p.AuctionId == id
                            &&
                            p.UserId
                                == currentUserId.Value
                        );


                // =================================================
                // 10. 최초 입찰이면 참가자 생성
                // =================================================
                if (participant == null)
                {
                    // ---------------------------------------------
                    // 보증금 부족
                    // ---------------------------------------------
                    if (user.AvailablePointBalance
                        < auction.DepositAmount)
                    {
                        await transaction.RollbackAsync();

                        TempData["BidError"] =
                            $"입찰 보증금이 부족합니다. " +
                            $"필요 보증금은 " +
                            $"{auction.DepositAmount:N0}P입니다.";

                        return RedirectToAction(
                            nameof(Bid),
                            new { id }
                        );
                    }


                    // ---------------------------------------------
                    // 사용 가능 포인트 → 동결 포인트
                    // ---------------------------------------------
                    user.AvailablePointBalance
                        -= auction.DepositAmount;

                    user.FrozenPointBalance
                        += auction.DepositAmount;


                    // ---------------------------------------------
                    // AuctionParticipant 생성
                    // ---------------------------------------------
                    participant =
                        new AuctionParticipant
                        {
                            AuctionId =
                                auction.AuctionId,

                            UserId =
                                currentUserId.Value,

                            DepositAmount =
                                auction.DepositAmount,

                            DepositStatus =
                                "Frozen",

                            JoinedAt =
                                now,
                        };


                    _context.AuctionParticipants
                        .Add(participant);


                    /*
                     * ParticipationId가 IDENTITY라면
                     * 먼저 SaveChanges 해야 실제 ID를
                     * 받을 수 있다.
                     */
                    await _context.SaveChangesAsync();


                    // ---------------------------------------------
                    // PointTransaction 기록
                    // ---------------------------------------------
                    var pointTransaction =
                        new PointTransaction
                        {
                            UserId =
                                currentUserId.Value,

                            PointChargeOrderId =
                                null,

                            ParticipationId =
                                participant.ParticipationId,

                            TransactionType =
                                "Freeze",

                            AvailablePointChange =
                                -auction.DepositAmount,

                            FrozenPointChange =
                                auction.DepositAmount,

                            AvailableBalanceAfter =
                                user.AvailablePointBalance,

                            FrozenBalanceAfter =
                                user.FrozenPointBalance,

                            Description =
                                $"경매 #{auction.AuctionId} " +
                                $"입찰 참가 보증금 동결"
                        };


                    _context.PointTransactions
                        .Add(pointTransaction);
                }
                else
                {
                    // =================================================
                    // 이미 참가한 사용자인데
                    // 보증금이 정상 동결 상태가 아닌 경우
                    // =================================================
                    if (participant.DepositStatus != "Frozen")
                    {
                        await transaction.RollbackAsync();

                        TempData["BidError"] =
                            "현재 해당 경매의 보증금 상태로는 " +
                            "입찰을 진행할 수 없습니다.";

                        return RedirectToAction(
                            nameof(Bid),
                            new { id }
                        );
                    }
                }


                // =================================================
                // 11. 실제 입찰 내역 생성
                // =================================================
                var newBid =
                    new AuctionBid
                    {
                        AuctionId =
                            auction.AuctionId,

                        ParticipationId =
                            participant.ParticipationId,

                        BidAmount =
                            bidAmount,

                        CreatedAt =
                            now
                    };


                _context.AuctionBids
                    .Add(newBid);


                // =================================================
                // 12. 마감 임박 자동 연장
                // 남은 시간이 10분 이하인 상태에서 정상 입찰되면
                // DB에 저장되는 Auctions.EndAt 자체를 10분 연장한다.
                //
                // 화면 타이머만 늘리는 것이 아니라 EndAt을 실제로 변경하고
                // 아래 SaveChangesAsync()에서 입찰 내역과 함께 저장하므로
                // 새로고침/다른 사용자 화면에서도 동일한 종료 시간이 보인다.
                // Serializable 트랜잭션 안에서 처리하므로 동시 입찰도
                // 순서대로 종료 시각에 반영된다.
                // =================================================
                TimeSpan remainingTime =
                    auction.EndAt - now;

                bool wasExtended =
                    remainingTime > TimeSpan.Zero
                    && remainingTime <= TimeSpan.FromMinutes(
                        AutoExtendThresholdMinutes
                    );

                if (wasExtended)
                {
                    auction.EndAt =
                        auction.EndAt.AddMinutes(
                            AutoExtendMinutes
                        );

                    auction.UpdatedAt = now;
                }


                // =================================================
                // 13. 최종 저장
                // =================================================
                await _context.SaveChangesAsync();


                await transaction.CommitAsync();


                TempData["BidSuccess"] = wasExtended
                    ? $"{bidAmount:N0}원으로 입찰되었습니다. " +
                      $"마감 임박 입찰로 종료 시간이 {AutoExtendMinutes}분 연장되었습니다. " +
                      $"새 종료 시각: {auction.EndAt:yyyy-MM-dd HH:mm:ss}"
                    : $"{bidAmount:N0}원으로 입찰되었습니다.";


                return RedirectToAction(
                    nameof(Details),
                    new { id }
                );
            }
            catch (OverflowException)
            {
                await transaction.RollbackAsync();


                TempData["BidError"] =
                    "입찰 금액이 허용 범위를 초과했습니다.";


                return RedirectToAction(
                    nameof(Bid),
                    new { id }
                );
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();

                throw;
            }
        }
    }
}
