using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.Helpers;
using SafeGG.Models;
using SafeGG.Services;
using System.Security.Claims;

namespace SafeGG.Controllers
{
    public class ItemsController : Controller
    {
        private readonly SafeGGDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly CommentModerationService _commentModerationService;

        public ItemsController(
            SafeGGDbContext context,
            IWebHostEnvironment environment,
            CommentModerationService commentModerationService)
        {
            _context = context;
            _environment = environment;
            _commentModerationService = commentModerationService;
        }


        // =====================================================
        // 상품 목록
        // 일반 판매 상품만 아이템 마켓에 표시
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Index(
            string? keyword,
            int? gameId,
            int? categoryId,
            long? minPrice,
            long? maxPrice,
            bool onSaleOnly = false,
            string sort = "newest",
            string view = "card")
        {
            if (minPrice.HasValue && minPrice.Value < 0)
            {
                minPrice = null;
            }

            if (maxPrice.HasValue && maxPrice.Value < 0)
            {
                maxPrice = null;
            }

            if (minPrice.HasValue && maxPrice.HasValue && minPrice.Value > maxPrice.Value)
            {
                (minPrice, maxPrice) = (maxPrice, minPrice);
            }

            // 쿼리 문자열을 임의로 변경해도 지원하는 값만 사용한다.
            sort = sort switch
            {
                "priceAsc" => "priceAsc",
                "priceDesc" => "priceDesc",
                "trustDesc" => "trustDesc",
                "popular" => "popular",
                _ => "newest"
            };
            view = view == "list" ? "list" : "card";

            var query = _context.Items
                .AsNoTracking()

                .Include(i => i.Game)

                .Include(i => i.Category)

                .Include(i => i.Server)

                .Include(i => i.Seller)
                    .ThenInclude(s => s.MerchantGrade)

                .Where(i =>
                    i.DeletedAt == null
                    &&
                    i.SaleType == "FixedPrice"
                    &&
                    i.ItemStatus != "Deleted"
                );

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string searchKeyword = keyword.Trim();
                query = query.Where(i =>
                    i.ItemName.Contains(searchKeyword) ||
                    i.Game.GameName.Contains(searchKeyword));
            }

            if (gameId.HasValue)
            {
                query = query.Where(i => i.GameId == gameId.Value);
            }

            if (categoryId.HasValue)
            {
                query = query.Where(i => i.CategoryId == categoryId.Value);
            }

            if (minPrice.HasValue)
            {
                query = query.Where(i => i.Price != null && i.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(i => i.Price != null && i.Price <= maxPrice.Value);
            }

            if (onSaleOnly)
            {
                query = query.Where(i => i.ItemStatus == "OnSale");
            }

            query = sort switch
            {
                "priceAsc" => query.OrderBy(i => i.Price ?? long.MaxValue),
                "priceDesc" => query.OrderByDescending(i => i.Price ?? 0),
                "trustDesc" => query
                    .OrderByDescending(i => i.Seller.TrustScore)
                    .ThenByDescending(i => i.CreatedAt),
                "popular" => query
                    .OrderByDescending(i => i.ViewCount)
                    .ThenByDescending(i => i.CreatedAt),
                _ => query.OrderByDescending(i => i.CreatedAt)
            };

            var items = await query.ToListAsync();

            ViewBag.Games = new SelectList(
                await _context.Games
                    .AsNoTracking()
                    .Where(g => g.IsActive)
                    .OrderBy(g => g.GameName)
                    .ToListAsync(),
                "GameId",
                "GameName",
                gameId);

            ViewBag.Categories = new SelectList(
                await _context.Categories
                    .AsNoTracking()
                    .Where(c => c.IsActive)
                    .OrderBy(c => c.DisplayOrder)
                    .ThenBy(c => c.CategoryName)
                    .ToListAsync(),
                "CategoryId",
                "CategoryName",
                categoryId);

            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.OnSaleOnly = onSaleOnly;
            ViewBag.HasFilter =
                !string.IsNullOrWhiteSpace(keyword)
                || gameId.HasValue
                || categoryId.HasValue
                || minPrice.HasValue
                || maxPrice.HasValue
                || onSaleOnly;

            ViewBag.Keyword = keyword?.Trim() ?? "";
            ViewBag.Sort = sort;
            ViewBag.ViewMode = view;
            ViewBag.SortOptions = new List<SelectListItem>
            {
                new("최신순", "newest", sort == "newest"),
                new("가격 낮은순", "priceAsc", sort == "priceAsc"),
                new("가격 높은순", "priceDesc", sort == "priceDesc"),
                new("판매자 신뢰도순", "trustDesc", sort == "trustDesc"),
                new("조회수순", "popular", sort == "popular")
            };
            ViewBag.ViewOptions = new List<SelectListItem>
            {
                new("카드형", "card", view == "card"),
                new("목록형", "list", view == "list")
            };


            return View(items);
        }



        // =====================================================
        // 선택한 게임의 활성 서버 목록
        // 서버가 등록되지 않은 게임은 빈 배열을 반환한다.
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> GetServers(int gameId)
        {
            if (gameId <= 0)
            {
                return Json(Array.Empty<object>());
            }

            var servers = await _context.Servers
                .AsNoTracking()
                .Where(s =>
                    s.IsActive
                    && s.GameId == gameId)
                .OrderBy(s => s.ServerName)
                .Select(s => new
                {
                    serverId = s.ServerId,
                    serverName = s.ServerName
                })
                .ToListAsync();

            return Json(servers);
        }


        // =====================================================
        // 상품 등록 화면
        // =====================================================
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Create(
            string? saleType = null)
        {
            await LoadSelectLists();


            /*
             * 경매 페이지의 상품 등록 버튼으로
             * 들어온 경우 Auction을 자동 선택할 수 있도록 사용
             */
            if (saleType == "Auction")
            {
                ViewBag.DefaultSaleType =
                    "Auction";
            }


            return View();
        }



        // =====================================================
        // 상품 등록
        // =====================================================
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            Item item,
            IFormFile? itemImage,
            long? minimumBidUnit,
            DateTime? auctionStartAt,
            DateTime? auctionEndAt,
            decimal? depositRate)
        {
            var userIdText =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );


            if (!long.TryParse(
                    userIdText,
                    out long sellerId))
            {
                return Unauthorized();
            }


            DateTime now =
                DateTime.Now;


            // =================================================
            // 서버 지정값
            // =================================================
            item.SellerId =
                sellerId;

            item.CreatedAt =
                now;

            item.ViewCount =
                0;

            item.ItemStatus =
                "OnSale";


            // =================================================
            // 서버에서 넣는 값 ModelState 제외
            // =================================================
            ModelState.Remove(
                nameof(Item.SellerId)
            );

            ModelState.Remove(
                nameof(Item.ItemStatus)
            );

            ModelState.Remove(
                nameof(Item.CreatedAt)
            );

            ModelState.Remove(
                nameof(Item.ViewCount)
            );

            ModelState.Remove(
                nameof(Item.UpdatedAt)
            );

            ModelState.Remove(
                nameof(Item.DeletedAt)
            );

            ModelState.Remove(
                nameof(Item.ImagePath)
            );


            // =================================================
            // Navigation Property 제외
            // =================================================
            ModelState.Remove(
                nameof(Item.Game)
            );

            ModelState.Remove(
                nameof(Item.Category)
            );

            ModelState.Remove(
                nameof(Item.Server)
            );

            ModelState.Remove(
                nameof(Item.Seller)
            );

            ModelState.Remove(
                nameof(Item.Auction)
            );

            ModelState.Remove(
                nameof(Item.Reports)
            );

            ModelState.Remove(
                nameof(Item.Trades)
            );


            // =================================================
            // 판매 방식 검사
            // =================================================
            if (item.SaleType != "FixedPrice"
                &&
                item.SaleType != "Auction")
            {
                ModelState.AddModelError(
                    nameof(Item.SaleType),
                    "판매 방식을 선택해주세요."
                );
            }


            // =================================================
            // 가격 검사
            // =================================================
            if (!item.Price.HasValue
                ||
                item.Price.Value <= 0)
            {
                ModelState.AddModelError(
                    nameof(Item.Price),
                    item.SaleType == "Auction"
                        ? "입찰 시작가를 입력해주세요."
                        : "판매 가격을 입력해주세요."
                );
            }


            // =================================================
            // 경매인 경우 추가 검사
            // =================================================
            if (item.SaleType == "Auction")
            {
                if (!minimumBidUnit.HasValue
                    ||
                    minimumBidUnit.Value <= 0)
                {
                    ModelState.AddModelError(
                        "",
                        "최소 입찰 단위를 입력해주세요."
                    );
                }


                if (!auctionStartAt.HasValue)
                {
                    ModelState.AddModelError(
                        "",
                        "경매 시작 시간을 입력해주세요."
                    );
                }


                if (!auctionEndAt.HasValue)
                {
                    ModelState.AddModelError(
                        "",
                        "경매 종료 시간을 입력해주세요."
                    );
                }


                if (auctionStartAt.HasValue
                    &&
                    auctionEndAt.HasValue
                    &&
                    auctionEndAt.Value
                        <= auctionStartAt.Value)
                {
                    ModelState.AddModelError(
                        "",
                        "경매 종료 시간은 시작 시간보다 뒤여야 합니다."
                    );
                }


                if (!depositRate.HasValue)
                {
                    depositRate =
                        10m;
                }


                if (depositRate.Value <= 0
                    ||
                    depositRate.Value > 100)
                {
                    ModelState.AddModelError(
                        "",
                        "보증금 비율은 0% 초과 100% 이하로 입력해주세요."
                    );
                }
            }

            // =================================================
            // 게임과 서버의 연결 관계 검증
            // 다른 게임의 서버 ID가 임의로 전송되거나
            // 게임을 바꾼 뒤 이전 서버 값이 남아 있어도 저장하지 않는다.
            // =================================================
            await NormalizeServerSelectionAsync(item);

            ValidateItemImage(itemImage);


            // =================================================
            // 검증 실패
            // =================================================
            if (!ModelState.IsValid)
            {
                await LoadSelectLists(
                    item.GameId,
                    item.CategoryId,
                    item.ServerId
                );


                ViewBag.MinimumBidUnit =
                    minimumBidUnit;

                ViewBag.AuctionStartAt =
                    auctionStartAt;

                ViewBag.AuctionEndAt =
                    auctionEndAt;

                ViewBag.DepositRate =
                    depositRate;


                return View(item);
            }

            // =================================================
            // 게시글 AI 검열
            // 상품명 + 상세 설명을 DB 저장 전에 한 번에 검사한다.
            // 경매 상품도 동일한 Item 등록 흐름을 사용하므로 함께 적용된다.
            // =================================================
            var postModerationResult =
                await _commentModerationService.CheckFieldsAsync(
                    new string?[]
                    {
                        item.ItemName,
                        item.Description
                    },
                    HttpContext.RequestAborted
                );

            if (!postModerationResult.IsAllowed)
            {
                ModelState.AddModelError(
                    string.Empty,
                    postModerationResult.UserMessage
                );

                await LoadSelectLists(
                    item.GameId,
                    item.CategoryId,
                    item.ServerId
                );

                ViewBag.MinimumBidUnit = minimumBidUnit;
                ViewBag.AuctionStartAt = auctionStartAt;
                ViewBag.AuctionEndAt = auctionEndAt;
                ViewBag.DepositRate = depositRate;

                return View(item);
            }

            var category = await _context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.CategoryId == item.CategoryId &&
                    c.IsActive);

            if (category == null)
            {
                ModelState.AddModelError(
                    nameof(Item.CategoryId),
                    "사용할 수 있는 카테고리를 선택해주세요.");

                await LoadSelectLists(item.GameId, item.CategoryId, item.ServerId);
                return View(item);
            }

            string? savedImagePath = null;

            if (itemImage != null && itemImage.Length > 0)
            {
                savedImagePath = await SaveItemImageAsync(itemImage);
            }

            item.ImagePath = savedImagePath
                ?? ItemImageHelper.GetDefaultImagePath(category);



            // =================================================
            // 하나의 트랜잭션으로 Item + Auction 저장
            // =================================================
            await using var transaction =
                await _context.Database
                    .BeginTransactionAsync();


            try
            {
                // =============================================
                // Item 저장
                // =============================================
                _context.Items.Add(item);

                await _context.SaveChangesAsync();


                // =============================================
                // 일반 판매
                // =============================================
                if (item.SaleType == "FixedPrice")
                {
                    await transaction.CommitAsync();


                    return RedirectToAction(
                        nameof(Details),
                        new
                        {
                            id = item.ItemId
                        }
                    );
                }



                // =============================================
                // 경매 판매
                // =============================================

                long startPrice =
                    item.Price!.Value;


                decimal rate =
                    depositRate ?? 10m;


                /*
                 * 시작가 × 보증금 비율
                 *
                 * 예:
                 * 시작가 100,000원
                 * 보증금 10%
                 * = 10,000P
                 */
                long depositAmount =
                    (long)Math.Ceiling(
                        startPrice
                        *
                        rate
                        /
                        100m
                    );


                DateTime startAt =
                    auctionStartAt!.Value;

                DateTime endAt =
                    auctionEndAt!.Value;


                string auctionStatus =
                    startAt <= now
                    &&
                    endAt > now
                        ? "Active"
                        : "Scheduled";


                var auction =
                    new Auction
                    {
                        ItemId =
                            item.ItemId,

                        StartPrice =
                            startPrice,

                        MinimumBidUnit =
                            minimumBidUnit!.Value,

                        DepositRate =
                            rate,

                        DepositAmount =
                            depositAmount,

                        StartAt =
                            startAt,

                        EndAt =
                            endAt,

                        AuctionStatus =
                            auctionStatus,

                        WinnerId =
                            null,

                        FinalPrice =
                            null,

                        CreatedAt =
                            now,

                        UpdatedAt =
                            null,

                        CompletedAt =
                            null
                    };


                _context.Auctions.Add(
                    auction
                );


                await _context.SaveChangesAsync();

                await transaction.CommitAsync();


                /*
                 * 경매 상품이면 아이템 마켓이 아니라
                 * 방금 생성한 경매 상세로 이동
                 */
                return RedirectToAction(
                    "Details",
                    "Auctions",
                    new
                    {
                        id = auction.AuctionId
                    }
                );
            }
            catch
            {
                await transaction.RollbackAsync();

                DeleteUploadedItemImage(savedImagePath);

                throw;
            }
        }



        // =====================================================
        // 상품 상세
        // =====================================================
        [HttpGet]
        public async Task<IActionResult> Details(long id)
        {
            var item =
                await _context.Items

                    .Include(i => i.Game)

                    .Include(i => i.Category)

                    .Include(i => i.Server)

                    .Include(i => i.Seller)
                        .ThenInclude(
                            s => s.MerchantGrade
                        )

                    .Include(i => i.Auction)

                    .Include(i => i.ItemComments
                        .OrderByDescending(c => c.CreatedAt)
                        .ThenByDescending(c => c.CommentId))
                        .ThenInclude(c => c.User)

                    .FirstOrDefaultAsync(i =>
                        i.ItemId == id
                        &&
                        i.DeletedAt == null
                    );


            if (item == null)
            {
                return NotFound();
            }


            /*
             * 경매 상품의 Item 상세 주소로
             * 직접 들어온 경우 경매 상세로 보내기
             */
            if (item.SaleType == "Auction"
                &&
                item.Auction != null)
            {
                return RedirectToAction(
                    "Details",
                    "Auctions",
                    new
                    {
                        id =
                            item.Auction.AuctionId
                    }
                );
            }


            var userIdText =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );


            bool hasCurrentUser =
                long.TryParse(
                    userIdText,
                    out long currentUserId
                );


            bool isOwner =
                hasCurrentUser
                &&
                currentUserId == item.SellerId;


            ViewBag.IsOwner =
                isOwner;

            long? nullableCurrentUserId =
    hasCurrentUser
        ? currentUserId
        : (long?)null;

            ViewBag.CurrentUserId =
                nullableCurrentUserId;


            // =================================================
            // 판매자 화면: 구매 요청자 목록
            // =================================================
            if (isOwner
                &&
                item.SaleType == "FixedPrice")
            {
                var purchaseRequests =
                    await _context.Trades
                        .Include(t => t.Buyer)
                            .ThenInclude(b => b.MerchantGrade)
                        .Where(t =>
                            t.ItemId == item.ItemId
                            &&
                            t.TradeType == "Direct"
                            &&
                            t.TradeStatus == "Requested"
                        )
                        .OrderBy(t =>
                            t.RequestedAt
                        )
                        .ToListAsync();


                ViewBag.PurchaseRequests =
                    purchaseRequests;


                // 현재 선택되어 진행 중인 거래
                var activeTrade =
                    await _context.Trades
                        .Include(t => t.Buyer)
                            .ThenInclude(b => b.MerchantGrade)
                        .FirstOrDefaultAsync(t =>
                            t.ItemId == item.ItemId
                            &&
                            (
                                t.TradeStatus == "Accepted"
                                ||
                                t.TradeStatus == "WaitingConfirmation"
                            )
                        );


                ViewBag.ActiveTrade =
                    activeTrade;
            }


            // =================================================
            // 구매자 화면: 내가 보낸 요청 / 현재 거래 상태
            // =================================================
            if (hasCurrentUser
                &&
                !isOwner
                &&
                item.SaleType == "FixedPrice")
            {
                var myTrade =
                    await _context.Trades
                        .Include(t => t.Seller)
                        .Where(t =>
                            t.ItemId == item.ItemId
                            &&
                            t.BuyerId == currentUserId
                            &&
                            t.TradeType == "Direct"
                            &&
                            t.TradeStatus != "Cancelled"
                        )
                        .OrderByDescending(t =>
                            t.CreatedAt
                        )
                        .FirstOrDefaultAsync();


                ViewBag.MyTrade =
                    myTrade;
            }


            item.ViewCount++;

            await _context.SaveChangesAsync();


            return View(item);
        }



        // =====================================================
        // 상품 댓글 등록
        // =====================================================
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddComment(
            long id,
            string content,
            long? parentCommentId = null)
        {
            var userIdText =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );


            if (!long.TryParse(
                    userIdText,
                    out long currentUserId
                ))
            {
                return Challenge();
            }


            string normalizedContent =
                (content ?? string.Empty).Trim();


            if (string.IsNullOrWhiteSpace(normalizedContent))
            {
                TempData["CommentError"] =
                    "댓글 내용을 입력해주세요.";

                return RedirectToAction(
                    nameof(Details),
                    new { id }
                );
            }


            if (normalizedContent.Length > 500)
            {
                TempData["CommentError"] =
                    "댓글은 500자 이하로 입력해주세요.";

                return RedirectToAction(
                    nameof(Details),
                    new { id }
                );
            }


            bool itemExists =
                await _context.Items.AnyAsync(i =>
                    i.ItemId == id
                    &&
                    i.DeletedAt == null
                    &&
                    i.SaleType == "FixedPrice"
                );


            if (!itemExists)
            {
                return NotFound();
            }

            if (parentCommentId.HasValue)
            {
                var parentComment =
                    await _context.ItemComments
                        .AsNoTracking()
                        .FirstOrDefaultAsync(c =>
                            c.CommentId == parentCommentId.Value
                            &&
                            c.ItemId == id
                        );


                if (parentComment == null)
                {
                    TempData["CommentError"] =
                        "답글을 작성할 원본 댓글을 찾을 수 없습니다.";

                    return RedirectToAction(
                        nameof(Details),
                        new { id }
                    );
                }


                // 대댓글에는 한 단계까지만 답글을 달 수 있다.
                if (parentComment.ParentCommentId.HasValue)
                {
                    parentCommentId =
                        parentComment.ParentCommentId;
                }
            }


            var moderationResult =
                await _commentModerationService.CheckAsync(
                    normalizedContent,
                    HttpContext.RequestAborted
                );


            if (!moderationResult.IsAllowed)
            {
                TempData["CommentError"] =
                    moderationResult.UserMessage;

                return RedirectToAction(
                    nameof(Details),
                    new { id }
                );
            }


            var comment =
                new ItemComment
                {
                    ItemId =
                        id,
                    UserId =
                        currentUserId,
                    ParentCommentId =
                        parentCommentId,
                    Content =
                        normalizedContent,
                    CreatedAt =
                        DateTime.Now
                };


            _context.ItemComments.Add(comment);

            await _context.SaveChangesAsync();


            TempData["CommentSuccess"] =
                "댓글이 등록되었습니다.";


            return RedirectToAction(
                nameof(Details),
                new { id }
            );
        }



        // =====================================================
        // 상품 댓글 수정
        // 작성자 본인의 댓글만 수정할 수 있다.
        // =====================================================
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditComment(
            long id,
            long commentId,
            string content)
        {
            var userIdText =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );


            if (!long.TryParse(
                    userIdText,
                    out long currentUserId
                ))
            {
                return Challenge();
            }


            var comment =
                await _context.ItemComments
                    .FirstOrDefaultAsync(c =>
                        c.CommentId == commentId
                        &&
                        c.ItemId == id
                    );


            if (comment == null)
            {
                return NotFound();
            }


            if (comment.UserId != currentUserId)
            {
                return Forbid();
            }


            string normalizedContent =
                (content ?? string.Empty).Trim();


            if (string.IsNullOrWhiteSpace(normalizedContent)
                || normalizedContent.Length > 500)
            {
                TempData["CommentError"] =
                    "댓글은 1자 이상 500자 이하로 입력해주세요.";

                return RedirectToAction(
                    nameof(Details),
                    new { id }
                );
            }


            var moderationResult =
                await _commentModerationService.CheckAsync(
                    normalizedContent,
                    HttpContext.RequestAborted
                );


            if (!moderationResult.IsAllowed)
            {
                TempData["CommentError"] =
                    moderationResult.UserMessage;

                return RedirectToAction(
                    nameof(Details),
                    new { id }
                );
            }


            comment.Content =
                normalizedContent;


            await _context.SaveChangesAsync();


            TempData["CommentSuccess"] =
                "댓글이 수정되었습니다.";


            return RedirectToAction(
                nameof(Details),
                new { id }
            );
        }



        // =====================================================
        // 상품 댓글 삭제
        // 원댓글 삭제 시 연결된 대댓글도 함께 삭제한다.
        // =====================================================
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComment(
            long id,
            long commentId)
        {
            var userIdText =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );


            if (!long.TryParse(
                    userIdText,
                    out long currentUserId
                ))
            {
                return Challenge();
            }


            var comment =
                await _context.ItemComments
                    .FirstOrDefaultAsync(c =>
                        c.CommentId == commentId
                        &&
                        c.ItemId == id
                    );


            if (comment == null)
            {
                return NotFound();
            }


            if (comment.UserId != currentUserId)
            {
                return Forbid();
            }


            var replies =
                await _context.ItemComments
                    .Where(c =>
                        c.ParentCommentId == comment.CommentId
                    )
                    .ToListAsync();


            if (replies.Count > 0)
            {
                _context.ItemComments.RemoveRange(replies);
            }


            _context.ItemComments.Remove(comment);

            await _context.SaveChangesAsync();


            TempData["CommentSuccess"] =
                "댓글이 삭제되었습니다.";


            return RedirectToAction(
                nameof(Details),
                new { id }
            );
        }



        // =====================================================
        // 상품 수정 화면
        // =====================================================
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Edit(long id)
        {
            var item =
                await _context.Items

                    .Include(i => i.Auction)

                    .FirstOrDefaultAsync(i =>
                        i.ItemId == id
                        &&
                        i.DeletedAt == null
                    );


            if (item == null)
            {
                return NotFound();
            }


            var userIdText =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );


            if (!long.TryParse(
                    userIdText,
                    out long currentUserId))
            {
                return Unauthorized();
            }


            if (item.SellerId
                != currentUserId)
            {
                return Forbid();
            }


            /*
             * 경매 상품은 경매 시작 후
             * 일반 상품 수정 페이지에서 판매방식을
             * 바꾸면 데이터가 꼬일 수 있으므로 차단
             */
            if (item.SaleType == "Auction"
                &&
                item.Auction != null)
            {
                TempData["AuctionError"] =
                    "경매로 등록된 상품은 일반 상품 수정 화면에서 변경할 수 없습니다.";


                return RedirectToAction(
                    "Details",
                    "Auctions",
                    new
                    {
                        id =
                            item.Auction.AuctionId
                    }
                );
            }


            await LoadSelectLists(
                item.GameId,
                item.CategoryId,
                item.ServerId
            );


            return View(item);
        }



        // =====================================================
        // 상품 수정
        // 일반 판매 상품
        // =====================================================
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            long id,
            Item item,
            IFormFile? itemImage)
        {
            if (id != item.ItemId)
            {
                return NotFound();
            }


            var existingItem =
                await _context.Items

                    .Include(i => i.Auction)

                    .FirstOrDefaultAsync(i =>
                        i.ItemId == id
                        &&
                        i.DeletedAt == null
                    );


            if (existingItem == null)
            {
                return NotFound();
            }


            var userIdText =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );


            if (!long.TryParse(
                    userIdText,
                    out long currentUserId))
            {
                return Unauthorized();
            }


            if (existingItem.SellerId
                != currentUserId)
            {
                return Forbid();
            }


            if (existingItem.Auction != null)
            {
                TempData["AuctionError"] =
                    "경매 상품은 일반 상품 수정 화면에서 변경할 수 없습니다.";


                return RedirectToAction(
                    "Details",
                    "Auctions",
                    new
                    {
                        id =
                            existingItem
                                .Auction
                                .AuctionId
                    }
                );
            }


            ModelState.Remove(
                nameof(Item.Game)
            );

            ModelState.Remove(
                nameof(Item.Category)
            );

            ModelState.Remove(
                nameof(Item.Server)
            );

            ModelState.Remove(
                nameof(Item.Seller)
            );

            ModelState.Remove(
                nameof(Item.Auction)
            );

            ModelState.Remove(
                nameof(Item.Reports)
            );

            ModelState.Remove(
                nameof(Item.Trades)
            );

            ModelState.Remove(
                nameof(Item.ImagePath)
            );

            ModelState.Remove(nameof(Item.SellerId));
            ModelState.Remove(nameof(Item.ItemStatus));
            ModelState.Remove(nameof(Item.CreatedAt));
            ModelState.Remove(nameof(Item.UpdatedAt));
            ModelState.Remove(nameof(Item.DeletedAt));
            ModelState.Remove(nameof(Item.ViewCount));

            // 게임 변경 시 이전 게임의 서버가 남지 않도록 정리한다.
            await NormalizeServerSelectionAsync(item);

            ValidateItemImage(itemImage);


            if (!ModelState.IsValid)
            {
                await LoadSelectLists(
                    item.GameId,
                    item.CategoryId,
                    item.ServerId
                );

                return View(item);
            }


            // =================================================
            // 수정 내용 AI 검열
            // 수정 시에도 상품명 + 상세 설명을 다시 검사한다.
            // =================================================
            var editModerationResult =
                await _commentModerationService.CheckFieldsAsync(
                    new string?[]
                    {
                        item.ItemName,
                        item.Description
                    },
                    HttpContext.RequestAborted
                );

            if (!editModerationResult.IsAllowed)
            {
                ModelState.AddModelError(
                    string.Empty,
                    editModerationResult.UserMessage
                );

                await LoadSelectLists(
                    item.GameId,
                    item.CategoryId,
                    item.ServerId
                );

                return View(item);
            }

            var selectedCategory = await _context.Categories
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.CategoryId == item.CategoryId &&
                    c.IsActive);

            if (selectedCategory == null)
            {
                ModelState.AddModelError(
                    nameof(Item.CategoryId),
                    "사용할 수 있는 카테고리를 선택해주세요.");

                await LoadSelectLists(
                    item.GameId,
                    item.CategoryId,
                    item.ServerId
                );

                return View(item);
            }


            existingItem.GameId =
                item.GameId;

            existingItem.CategoryId =
                item.CategoryId;

            existingItem.ServerId =
                item.ServerId;

            existingItem.ItemName =
                item.ItemName;

            existingItem.Description =
                item.Description;

            existingItem.Price =
                item.Price;

            existingItem.Quantity =
                item.Quantity;

            string? savedImagePath = null;

            if (itemImage != null && itemImage.Length > 0)
            {
                savedImagePath = await SaveItemImageAsync(itemImage);
                existingItem.ImagePath = savedImagePath;
            }
            else if (string.IsNullOrWhiteSpace(existingItem.ImagePath)
                || existingItem.ImagePath.StartsWith(
                    "/images/categories/",
                    StringComparison.OrdinalIgnoreCase))
            {
                existingItem.ImagePath =
                    ItemImageHelper.GetDefaultImagePath(selectedCategory);
            }


            /*
             * 기존 일반판매 상품을 수정하면서
             * Auction으로 바꾸는 것은 차단.
             *
             * 경매는 등록 시점에 Auction 레코드도
             * 동시에 생성해야 하기 때문.
             */
            existingItem.SaleType =
                "FixedPrice";


            existingItem.UpdatedAt =
                DateTime.Now;


            try
            {
                await _context.SaveChangesAsync();
            }
            catch
            {
                DeleteUploadedItemImage(savedImagePath);
                throw;
            }


            return RedirectToAction(
                nameof(Details),
                new
                {
                    id =
                        existingItem.ItemId
                }
            );
        }



        // =====================================================
        // 상품 / 경매 삭제
        // =====================================================
        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(long id)
        {
            var item =
                await _context.Items

                    .Include(i => i.Auction)

                    .FirstOrDefaultAsync(i =>
                        i.ItemId == id
                        &&
                        i.DeletedAt == null
                    );


            if (item == null)
            {
                return NotFound();
            }


            var userIdText =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );


            if (!long.TryParse(
                    userIdText,
                    out long currentUserId))
            {
                return Unauthorized();
            }


            if (item.SellerId
                != currentUserId)
            {
                return Forbid();
            }


            DateTime now =
                DateTime.Now;



            // =================================================
            // 경매 상품
            // =================================================
            if (item.Auction != null)
            {
                long auctionId =
                    item.Auction.AuctionId;


                /*
                 * 입찰자가 있는 경매를 삭제해버리면
                 * 보증금 동결 데이터가 남기 때문에 차단.
                 */
                bool hasBid =
                    await _context.AuctionBids

                        .AnyAsync(b =>
                            b.AuctionId
                            == auctionId
                        );


                if (hasBid)
                {
                    TempData["AuctionError"] =
                        "이미 입찰이 진행된 경매는 삭제할 수 없습니다.";


                    return RedirectToAction(
                        "Details",
                        "Auctions",
                        new
                        {
                            id =
                                auctionId
                        }
                    );
                }


                item.Auction.AuctionStatus =
                    "Cancelled";

                item.Auction.UpdatedAt =
                    now;


                item.DeletedAt =
                    now;

                item.UpdatedAt =
                    now;

                item.ItemStatus =
                    "Deleted";


                await _context.SaveChangesAsync();


                return RedirectToAction(
                    "Index",
                    "Auctions"
                );
            }



            // =================================================
            // 일반 판매 상품
            // =================================================
            item.DeletedAt =
                now;

            item.UpdatedAt =
                now;

            item.ItemStatus =
                "Deleted";


            await _context.SaveChangesAsync();


            return RedirectToAction(
                nameof(Index)
            );
        }



        private static readonly HashSet<string> AllowedImageExtensions =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ".jpg", ".jpeg", ".png", ".webp", ".gif"
            };

        private static readonly HashSet<string> AllowedImageContentTypes =
            new(StringComparer.OrdinalIgnoreCase)
            {
                "image/jpeg", "image/png", "image/webp", "image/gif"
            };

        private const long MaximumImageSize = 5 * 1024 * 1024;

        private void ValidateItemImage(IFormFile? itemImage)
        {
            if (itemImage == null || itemImage.Length == 0)
            {
                return;
            }

            string extension = Path.GetExtension(itemImage.FileName);

            if (!AllowedImageExtensions.Contains(extension) ||
                !AllowedImageContentTypes.Contains(itemImage.ContentType))
            {
                ModelState.AddModelError(
                    "itemImage",
                    "JPG, JPEG, PNG, WEBP, GIF 이미지만 등록할 수 있습니다.");
            }

            if (itemImage.Length > MaximumImageSize)
            {
                ModelState.AddModelError(
                    "itemImage",
                    "상품 이미지는 5MB 이하로 등록해주세요.");
            }
        }

        private async Task<string> SaveItemImageAsync(IFormFile itemImage)
        {
            string extension = Path.GetExtension(itemImage.FileName).ToLowerInvariant();
            string fileName = $"{Guid.NewGuid():N}{extension}";
            string directory = Path.Combine(
                _environment.WebRootPath,
                "uploads",
                "items");

            Directory.CreateDirectory(directory);

            string physicalPath = Path.Combine(directory, fileName);

            await using var stream = new FileStream(
                physicalPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None);

            await itemImage.CopyToAsync(stream);

            return $"/uploads/items/{fileName}";
        }

        private void DeleteUploadedItemImage(string? imagePath)
        {
            if (string.IsNullOrWhiteSpace(imagePath) ||
                !imagePath.StartsWith(
                    "/uploads/items/",
                    StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string fileName = Path.GetFileName(imagePath);
            string physicalPath = Path.Combine(
                _environment.WebRootPath,
                "uploads",
                "items",
                fileName);

            if (System.IO.File.Exists(physicalPath))
            {
                System.IO.File.Delete(physicalPath);
            }
        }

        // =====================================================
        // 서버 선택값 정리
        // 선택한 서버가 해당 게임 소속이 아니면 서버 선택을 해제한다.
        // =====================================================
        private async Task NormalizeServerSelectionAsync(Item item)
        {
            if (!item.ServerId.HasValue)
            {
                return;
            }

            bool isValidServer = await _context.Servers
                .AsNoTracking()
                .AnyAsync(s =>
                    s.ServerId == item.ServerId.Value
                    && s.GameId == item.GameId
                    && s.IsActive);

            if (isValidServer)
            {
                return;
            }

            item.ServerId = null;
            ModelState.Remove(nameof(Item.ServerId));
        }


        // =====================================================
        // 게임 / 카테고리 / 서버
        // =====================================================
        private async Task LoadSelectLists(
            int? gameId = null,
            int? categoryId = null,
            int? serverId = null)
        {
            var games =
                await _context.Games

                    .Where(g =>
                        g.IsActive
                    )

                    .OrderBy(g =>
                        g.DisplayOrder
                    )

                    .ToListAsync();


            var categories =
                await _context.Categories

                    .Where(c =>
                        c.IsActive
                    )

                    .OrderBy(c =>
                        c.DisplayOrder
                    )

                    .ToListAsync();


            var servers = gameId.HasValue
                ? await _context.Servers
                    .Where(s =>
                        s.IsActive
                        && s.GameId == gameId.Value
                    )
                    .OrderBy(s =>
                        s.ServerName
                    )
                    .ToListAsync()
                : new List<Server>();


            ViewBag.Games =
                new SelectList(
                    games,
                    "GameId",
                    "GameName",
                    gameId
                );


            ViewBag.Categories =
                new SelectList(
                    categories,
                    "CategoryId",
                    "CategoryName",
                    categoryId
                );


            ViewBag.Servers =
                new SelectList(
                    servers,
                    "ServerId",
                    "ServerName",
                    serverId
                );
        }
    }
}
