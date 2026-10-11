using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.Models;
using System.Security.Claims;
using System.Data;

namespace SafeGG.Controllers
{
    [Authorize]
    public class TradesController : Controller
    {
        private readonly SafeGGDbContext _context;

        public TradesController(SafeGGDbContext context)
        {
            _context = context;
        }


        // =====================================================
        // 현재 로그인 사용자 ID
        // =====================================================
        private long? GetCurrentUserId()
        {
            string? userIdText =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );

            if (long.TryParse(
                    userIdText,
                    out long userId))
            {
                return userId;
            }

            return null;
        }


        // =====================================================
        // 구매 요청
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Purchase(long itemId)
        {
            long? buyerId =
                GetCurrentUserId();

            if (!buyerId.HasValue)
            {
                return Unauthorized();
            }


            var item =
                await _context.Items
                    .FirstOrDefaultAsync(i =>
                        i.ItemId == itemId
                        &&
                        i.DeletedAt == null
                    );


            if (item == null)
            {
                return NotFound();
            }


            // 판매 중인 일반 상품만 구매 요청 가능
            if (item.ItemStatus != "OnSale")
            {
                TempData["TradeError"] =
                    "현재 구매 요청을 할 수 없는 상품입니다.";

                return RedirectToAction(
                    "Details",
                    "Items",
                    new { id = itemId }
                );
            }


            if (item.SaleType != "FixedPrice")
            {
                TempData["TradeError"] =
                    "일반 구매 요청이 가능한 상품이 아닙니다.";

                return RedirectToAction(
                    "Details",
                    "Items",
                    new { id = itemId }
                );
            }


            // 자신의 상품 구매 금지
            if (item.SellerId == buyerId.Value)
            {
                TempData["TradeError"] =
                    "자신이 등록한 상품은 구매할 수 없습니다.";

                return RedirectToAction(
                    "Details",
                    "Items",
                    new { id = itemId }
                );
            }


            /*
             * 여러 명의 구매 요청을 받을 수 있도록
             * 상품 전체에 대한 Requested 존재 여부는 막지 않는다.
             * 대신 같은 사용자의 중복 요청만 막는다.
             */
            bool duplicateRequest =
                await _context.Trades.AnyAsync(t =>
                    t.ItemId == itemId
                    &&
                    t.BuyerId == buyerId.Value
                    &&
                    (
                        t.TradeStatus == "Requested"
                        ||
                        t.TradeStatus == "Accepted"
                        ||
                        t.TradeStatus == "WaitingConfirmation"
                    )
                );


            if (duplicateRequest)
            {
                TempData["TradeError"] =
                    "이미 이 상품에 구매 요청을 보냈거나 거래가 진행 중입니다.";

                return RedirectToAction(
                    "Details",
                    "Items",
                    new { id = itemId }
                );
            }


            // 혹시 이미 다른 구매자와 거래가 시작된 경우 차단
            bool acceptedTradeExists =
                await _context.Trades.AnyAsync(t =>
                    t.ItemId == itemId
                    &&
                    (
                        t.TradeStatus == "Accepted"
                        ||
                        t.TradeStatus == "WaitingConfirmation"
                    )
                );


            if (acceptedTradeExists)
            {
                TempData["TradeError"] =
                    "이미 다른 구매자와 거래가 진행 중인 상품입니다.";

                return RedirectToAction(
                    "Details",
                    "Items",
                    new { id = itemId }
                );
            }


            DateTime now =
                DateTime.Now;


            var trade =
                new Trade
                {
                    ItemId =
                        item.ItemId,

                    BuyerId =
                        buyerId.Value,

                    SellerId =
                        item.SellerId,

                    TradeAmount =
                        item.Price ?? 0,

                    TradeType =
                        "Direct",

                    TradeStatus =
                        "Requested",

                    RequestedAt =
                        now,

                    CreatedAt =
                        now,

                    UpdatedAt =
                        now
                };


            _context.Trades.Add(trade);


            /*
             * 요청만 들어온 단계에서는 ItemStatus를 Trading으로
             * 바꾸지 않는다. 그래야 판매자가 여러 구매 요청자 중
             * 한 명을 선택할 수 있다.
             */
            await _context.SaveChangesAsync();


            TempData["TradeSuccess"] =
                "판매자에게 구매 요청을 보냈습니다.";


            return RedirectToAction(
                "Details",
                "Items",
                new { id = itemId }
            );
        }



        // =====================================================
        // 판매 요청 수락
        // 글을 등록한 판매자만 가능
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Accept(long id)
        {
            long? sellerId =
                GetCurrentUserId();

            if (!sellerId.HasValue)
            {
                return Unauthorized();
            }


            await using var transaction =
                await _context.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable
                );


            try
            {
                var trade =
                    await _context.Trades
                        .Include(t => t.Item)
                        .FirstOrDefaultAsync(t =>
                            t.TradeId == id
                        );


                if (trade == null)
                {
                    await transaction.RollbackAsync();
                    return NotFound();
                }


                // 판매자 본인만 수락 가능
                if (trade.SellerId != sellerId.Value)
                {
                    await transaction.RollbackAsync();
                    return Forbid();
                }


                // 요청 대기 상태에서만 수락 가능
                if (trade.TradeStatus != "Requested")
                {
                    await transaction.RollbackAsync();

                    TempData["TradeError"] =
                        "이미 처리된 구매 요청입니다.";

                    return RedirectToAction(
                        "Details",
                        "Items",
                        new { id = trade.ItemId }
                    );
                }


                if (trade.Item == null
                    ||
                    trade.Item.DeletedAt != null)
                {
                    await transaction.RollbackAsync();

                    TempData["TradeError"] =
                        "상품 정보를 확인할 수 없습니다.";

                    return RedirectToAction(
                        nameof(Details),
                        new { id = trade.TradeId }
                    );
                }


                // 이미 다른 구매자와 거래가 시작되었는지 다시 확인
                bool anotherAcceptedTradeExists =
                    await _context.Trades.AnyAsync(t =>
                        t.ItemId == trade.ItemId
                        &&
                        t.TradeId != trade.TradeId
                        &&
                        (
                            t.TradeStatus == "Accepted"
                            ||
                            t.TradeStatus == "WaitingConfirmation"
                        )
                    );


                if (anotherAcceptedTradeExists)
                {
                    await transaction.RollbackAsync();

                    TempData["TradeError"] =
                        "이미 다른 구매자와 거래가 진행 중입니다.";

                    return RedirectToAction(
                        "Details",
                        "Items",
                        new { id = trade.ItemId }
                    );
                }


                DateTime now =
                    DateTime.Now;


                trade.TradeStatus =
                    "Accepted";

                trade.AcceptedAt =
                    now;

                trade.PurchaseDeadlineAt =
                    now.AddDays(1);

                trade.UpdatedAt =
                    now;


                // 수락된 시점부터 상품은 거래 진행 중
                trade.Item.ItemStatus =
                    "Trading";

                trade.Item.UpdatedAt =
                    now;


                /*
                 * 판매자가 한 요청을 수락하면
                 * 같은 상품에 들어온 나머지 Requested 요청은 자동 취소한다.
                 */
                var otherRequests =
                    await _context.Trades
                        .Where(t =>
                            t.ItemId == trade.ItemId
                            &&
                            t.TradeId != trade.TradeId
                            &&
                            t.TradeStatus == "Requested"
                        )
                        .ToListAsync();


                foreach (var other in otherRequests)
                {
                    other.TradeStatus =
                        "Cancelled";

                    other.CancelledAt =
                        now;

                    other.CancelReason =
                        "판매자가 다른 구매 요청을 수락했습니다.";

                    other.UpdatedAt =
                        now;
                }


                await _context.SaveChangesAsync();

                await transaction.CommitAsync();


                TempData["TradeSuccess"] =
                    "구매 요청을 수락했습니다. 이제 아이템 전달 단계로 진행해주세요.";


                return RedirectToAction(
                    "Details",
                    "Items",
                    new { id = trade.ItemId }
                );
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }



        // =====================================================
        // 판매 요청 거절
        // 글을 등록한 판매자만 가능
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(long id)
        {
            long? sellerId =
                GetCurrentUserId();

            if (!sellerId.HasValue)
            {
                return Unauthorized();
            }


            var trade =
                await _context.Trades
                    .Include(t => t.Item)
                    .FirstOrDefaultAsync(t =>
                        t.TradeId == id
                    );


            if (trade == null)
            {
                return NotFound();
            }


            // 판매자 본인만 거절 가능
            if (trade.SellerId != sellerId.Value)
            {
                return Forbid();
            }


            // 요청 대기 상태에서만 거절 가능
            if (trade.TradeStatus != "Requested")
            {
                TempData["TradeError"] =
                    "이미 처리된 구매 요청입니다.";

                return RedirectToAction(
                    "Details",
                    "Items",
                    new { id = trade.ItemId }
                );
            }


            DateTime now =
                DateTime.Now;


            trade.TradeStatus =
                "Cancelled";

            trade.CancelledAt =
                now;

            trade.CancelReason =
                "판매자가 구매 요청을 거절했습니다.";

            trade.UpdatedAt =
                now;


            /*
             * 단순 요청 거절 단계에서는 상품은 계속 OnSale이다.
             * 이미 다른 구매자와 거래 중이라면 기존 상태를 유지한다.
             */
            bool activeTradeExists =
                await _context.Trades.AnyAsync(t =>
                    t.ItemId == trade.ItemId
                    &&
                    t.TradeId != trade.TradeId
                    &&
                    (
                        t.TradeStatus == "Accepted"
                        ||
                        t.TradeStatus == "WaitingConfirmation"
                    )
                );


            if (trade.Item != null
                &&
                trade.Item.DeletedAt == null
                &&
                !activeTradeExists)
            {
                trade.Item.ItemStatus =
                    "OnSale";

                trade.Item.UpdatedAt =
                    now;
            }


            await _context.SaveChangesAsync();


            TempData["TradeSuccess"] =
                "구매 요청을 거절했습니다.";


            return RedirectToAction(
                "Details",
                "Items",
                new { id = trade.ItemId }
            );
        }



        // =====================================================
        // 판매자 아이템 전달 완료
        // 판매자만 가능
        // Accepted -> WaitingConfirmation
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SellerComplete(long id)
        {
            long? sellerId =
                GetCurrentUserId();

            if (!sellerId.HasValue)
            {
                return Unauthorized();
            }


            var trade =
                await _context.Trades
                    .Include(t => t.Item)
                    .FirstOrDefaultAsync(t =>
                        t.TradeId == id
                    );


            if (trade == null)
            {
                return NotFound();
            }


            // 판매자 본인만 처리 가능
            if (trade.SellerId != sellerId.Value)
            {
                return Forbid();
            }


            // 수락된 거래에서만 전달 완료 가능
            if (trade.TradeStatus != "Accepted")
            {
                TempData["TradeError"] =
                    "아이템 전달 완료 처리를 할 수 없는 거래 상태입니다.";

                return RedirectToAction(
                    nameof(Details),
                    new
                    {
                        id = trade.TradeId
                    }
                );
            }


            if (trade.Item == null
                ||
                trade.Item.DeletedAt != null)
            {
                TempData["TradeError"] =
                    "상품 정보를 확인할 수 없습니다.";

                return RedirectToAction(
                    nameof(Details),
                    new
                    {
                        id = trade.TradeId
                    }
                );
            }


            DateTime now =
                DateTime.Now;


            // 판매자 전달 완료 -> 구매자 확인 대기
            trade.TradeStatus =
                "WaitingConfirmation";

            trade.DeliveredAt =
                now;

            trade.UpdatedAt =
                now;


            // 최종 확인 전까지 상품은 계속 거래 진행 상태
            trade.Item.ItemStatus =
                "Trading";

            trade.Item.UpdatedAt =
                now;


            await _context.SaveChangesAsync();


            TempData["TradeSuccess"] =
                "아이템 전달 완료 처리가 되었습니다. 구매자의 거래 완료 확인을 기다려주세요.";


            return RedirectToAction(
                nameof(Details),
                new
                {
                    id = trade.TradeId
                }
            );
        }



        // =====================================================
        // 구매자 거래 완료 확인
        // 구매자만 가능
        // WaitingConfirmation -> Completed
        // =====================================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BuyerComplete(long id)
        {
            long? buyerId =
                GetCurrentUserId();

            if (!buyerId.HasValue)
            {
                return Unauthorized();
            }


            var trade =
                await _context.Trades
                    .Include(t => t.Item)
                    .FirstOrDefaultAsync(t =>
                        t.TradeId == id
                    );


            if (trade == null)
            {
                return NotFound();
            }


            // 구매자 본인만 최종 완료 가능
            if (trade.BuyerId != buyerId.Value)
            {
                return Forbid();
            }


            // 판매자가 먼저 전달 완료한 거래만 처리 가능
            if (trade.TradeStatus != "WaitingConfirmation")
            {
                TempData["TradeError"] =
                    "거래 완료 처리를 할 수 없는 거래 상태입니다.";

                return RedirectToAction(
                    nameof(Details),
                    new
                    {
                        id = trade.TradeId
                    }
                );
            }


            DateTime now =
                DateTime.Now;


            // 최종 거래 완료
            trade.TradeStatus =
                "Completed";

            trade.CompletedAt =
                now;

            trade.UpdatedAt =
                now;


            // 상품도 판매 완료 상태로 변경
            if (trade.Item != null)
            {
                trade.Item.ItemStatus =
                    "Sold";

                trade.Item.UpdatedAt =
                    now;
            }


            await _context.SaveChangesAsync();


            /*
             * 경매 거래인 경우 낙찰자의 보증금 반환은
             * AuctionBackgroundService가 Completed 상태를
             * 확인한 뒤 자동으로 처리한다.
             */
            TempData["TradeSuccess"] =
                "거래가 최종 완료되었습니다.";


            return RedirectToAction(
                nameof(Details),
                new
                {
                    id = trade.TradeId
                }
            );
        }



        // =====================================================
        // 거래 상세
        // 구매자 / 판매자만 접근
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Details(long id)
        {
            long? userId =
                GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Unauthorized();
            }


            var trade =
                await _context.Trades

                    .Include(t => t.Item)
                        .ThenInclude(i => i.Game)

                    .Include(t => t.Buyer)

                    .Include(t => t.Seller)

                    .FirstOrDefaultAsync(t =>
                        t.TradeId == id
                    );


            if (trade == null)
            {
                return NotFound();
            }


            if (trade.BuyerId != userId.Value
                &&
                trade.SellerId != userId.Value)
            {
                return Forbid();
            }

            long targetUserId =
                trade.BuyerId == userId.Value
                    ? trade.SellerId
                    : trade.BuyerId;

            bool alreadyRecommended =
                await _context.Reviews.AnyAsync(r =>
                    r.WriterId == userId.Value &&
                    r.TargetUserId == targetUserId &&
                    r.IsRecommended
                );

            ViewBag.TargetUserId = targetUserId;
            ViewBag.AlreadyRecommended = alreadyRecommended;

            bool alreadyReviewed =
                await _context.Reviews.AnyAsync(r =>
                    r.TradeId == id &&
                    r.WriterId == userId.Value
                );

            ViewBag.AlreadyReviewed = alreadyReviewed;


            ViewBag.IsBuyer =
                trade.BuyerId == userId.Value;

            ViewBag.IsSeller =
                trade.SellerId == userId.Value;


            return View(trade);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Recommend(
    long id,
    byte rating,
    bool isRecommended)
        {
            long? userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            var trade = await _context.Trades
                .FirstOrDefaultAsync(t => t.TradeId == id);

            if (trade == null)
            {
                return NotFound();
            }

            if (trade.TradeStatus != "Completed")
            {
                TempData["TradeError"] =
                    "완료된 거래에서만 상대방을 평가할 수 있습니다.";

                return RedirectToAction(nameof(Details), new { id });
            }

            if (trade.BuyerId != userId.Value &&
                trade.SellerId != userId.Value)
            {
                return Forbid();
            }

            if (rating < 1 || rating > 5)
            {
                TempData["TradeError"] =
                    "평점은 1점부터 5점 사이에서 선택해주세요.";

                return RedirectToAction(nameof(Details), new { id });
            }

            bool alreadyReviewed =
                await _context.Reviews.AnyAsync(r =>
                    r.TradeId == id &&
                    r.WriterId == userId.Value
                );

            if (alreadyReviewed)
            {
                TempData["TradeError"] =
                    "이미 평가한 거래입니다.";

                return RedirectToAction(nameof(Details), new { id });
            }

            long targetUserId =
                trade.BuyerId == userId.Value
                    ? trade.SellerId
                    : trade.BuyerId;

            bool alreadyRecommended =
                await _context.Reviews.AnyAsync(r =>
                    r.WriterId == userId.Value &&
                    r.TargetUserId == targetUserId &&
                    r.IsRecommended
                );

            var review = new Review
            {
                TradeId = id,
                WriterId = userId.Value,
                TargetUserId = targetUserId,
                Rating = rating,
                Content = null,
                IsVisible = true,
                IsRecommended =
                    isRecommended && !alreadyRecommended,
                CreatedAt = DateTime.Now
            };

            _context.Reviews.Add(review);

            await _context.SaveChangesAsync();

            TempData["TradeSuccess"] =
                "거래 평가가 등록되었습니다.";

            return RedirectToAction(nameof(Details), new { id });
        }


        // =====================================================
        // 내 구매 기록
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Purchases()
        {
            long? userId =
                GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Unauthorized();
            }


            var trades =
                await _context.Trades

                    .Include(t => t.Item)
                        .ThenInclude(i => i.Game)

                    .Include(t => t.Seller)

                    .Where(t =>
                        t.BuyerId == userId.Value
                    )

                    .OrderByDescending(t =>
                        t.CreatedAt
                    )

                    .ToListAsync();


            return View(trades);
        }



        // =====================================================
        // 내 판매 기록
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Sales()
        {
            long? userId =
                GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Unauthorized();
            }


            var trades =
                await _context.Trades

                    .Include(t => t.Item)
                        .ThenInclude(i => i.Game)

                    .Include(t => t.Buyer)

                    .Where(t =>
                        t.SellerId == userId.Value
                    )

                    .OrderByDescending(t =>
                        t.CreatedAt
                    )

                    .ToListAsync();


            return View(trades);
        }


        // =====================================================
        // 내 거래내역
        // 구매 + 판매 거래 조회 + 게임별 거래 단계 판정
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> History()
        {
            long? userId = GetCurrentUserId();

            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            var trades = await _context.Trades
                .Include(t => t.Item)
                    .ThenInclude(i => i.Game)
                .Include(t => t.Buyer)
                .Include(t => t.Seller)
                .Where(t =>
                    t.BuyerId == userId.Value ||
                    t.SellerId == userId.Value)
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            var difficultyRules = await _context.TradeDifficultyRules
                .OrderBy(r => r.LevelOrder)
                .ToListAsync();

            var difficultyByTrade = new Dictionary<long, string>();

            foreach (var trade in trades)
            {
                var rule = difficultyRules.FirstOrDefault(r =>
                    r.GameId == trade.Item.GameId &&
                    trade.TradeAmount >= r.MinAmount &&
                    (r.MaxAmount == null || trade.TradeAmount <= r.MaxAmount));

                difficultyByTrade[trade.TradeId] =
                    rule?.DifficultyName ?? "기준 없음";
            }

            ViewBag.CurrentUserId = userId.Value;
            ViewBag.DifficultyByTrade = difficultyByTrade;

            return View(trades);
        }
    }
}
