using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.Models;
using SafeGG.ViewModels;

namespace SafeGG.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly SafeGGDbContext _context;

        public HomeController(
            ILogger<HomeController> logger,
            SafeGGDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(int? gameId)
        {
            // 메인 화면의 게임 버튼은 DB의 활성 게임을 그대로 사용한다.
            var games = await _context.Games
                .AsNoTracking()
                .Where(g => g.IsActive)
                .OrderBy(g => g.DisplayOrder)
                .ThenBy(g => g.GameName)
                .Select(g => new HomeGameViewModel
                {
                    GameId = g.GameId,
                    GameName = g.GameName
                })
                .ToListAsync();

            // 주소창에서 존재하지 않는 GameId를 넣어도 전체 화면으로 안전하게 처리한다.
            int? selectedGameId =
                gameId.HasValue && games.Any(g => g.GameId == gameId.Value)
                    ? gameId.Value
                    : null;

            string? selectedGameName = selectedGameId.HasValue
                ? games.First(g => g.GameId == selectedGameId.Value).GameName
                : null;

            IQueryable<Item> itemQuery = _context.Items
                .AsNoTracking()
                .Include(i => i.Game)
                .Include(i => i.Category)
                .Include(i => i.Seller)
                    .ThenInclude(s => s.MerchantGrade)
                .Include(i => i.Auction)
                .Where(i =>
                    i.DeletedAt == null &&
                    i.ItemStatus == "OnSale");

            if (selectedGameId.HasValue)
            {
                // 게임 선택 시 일반거래(FixedPrice) + 경매(Auction)를 모두 포함한다.
                itemQuery = itemQuery
                    .Where(i => i.GameId == selectedGameId.Value);
            }

            List<Item> items;

            if (selectedGameId.HasValue)
            {
                // 특정 게임은 해당 게임의 판매 중 상품을 모두 표시한다.
                items = await itemQuery
                    .OrderByDescending(i => i.ViewCount)
                    .ThenByDescending(i => i.CreatedAt)
                    .ToListAsync();
            }
            else
            {
                // "전체" 또는 첫 진입은 기존 메인 화면처럼 인기 상품 5개만 표시한다.
                items = await itemQuery
                    .OrderByDescending(i => i.ViewCount)
                    .ThenByDescending(i => i.CreatedAt)
                    .Take(5)
                    .ToListAsync();
            }

            var auctionIds = items
                .Where(i => i.Auction != null)
                .Select(i => i.Auction!.AuctionId)
                .ToList();

            var currentBids = auctionIds.Count == 0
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

            var model = new HomeIndexViewModel
            {
                Games = games,
                SelectedGameId = selectedGameId,
                SelectedGameName = selectedGameName,
                PopularItems = items.Select(item =>
                {
                    var auctionId = item.Auction?.AuctionId;
                    long price;

                    if (item.Auction != null)
                    {
                        if (item.Auction.FinalPrice.HasValue)
                        {
                            price = item.Auction.FinalPrice.Value;
                        }
                        else if (currentBids.TryGetValue(item.Auction.AuctionId, out var currentBid))
                        {
                            price = currentBid;
                        }
                        else
                        {
                            price = item.Auction.StartPrice;
                        }
                    }
                    else
                    {
                        price = item.Price ?? 0;
                    }

                    return new HomePopularItemViewModel
                    {
                        ItemId = item.ItemId,
                        AuctionId = auctionId,
                        SaleType = item.SaleType,
                        GameName = item.Game?.GameName ?? "-",
                        ItemName = item.ItemName,
                        CategoryName = item.Category?.CategoryName ?? "기타",
                        ImagePath = item.ImagePath
                            ?? item.Category?.DefaultImagePath
                            ?? "/images/categories/other.png",
                        Quantity = item.Quantity,
                        DisplayPrice = price,
                        SellerNickname = item.Seller?.Nickname ?? "-",
                        MerchantGradeName = item.Seller?.MerchantGrade?.GradeName ?? "일반상인",
                        TrustScore = item.Seller?.TrustScore ?? 0,
                        CreatedAt = item.CreatedAt
                    };
                }).ToList()
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
