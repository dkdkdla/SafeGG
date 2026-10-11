using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.Models;
using SafeGG.Services;
using SafeGG.ViewModels;
using System.Security.Claims;

namespace SafeGG.Controllers;

[Authorize]
public class DisputesController : Controller
{
    private const long MaxEvidenceFileSize = 5 * 1024 * 1024;

    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> AllowedImageContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    private readonly SafeGGDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly CommentModerationService _commentModerationService;

    public DisputesController(
        SafeGGDbContext context,
        IWebHostEnvironment environment,
        CommentModerationService commentModerationService)
    {
        _context = context;
        _environment = environment;
        _commentModerationService = commentModerationService;
    }

    private long? CurrentUserId()
    {
        return long.TryParse(
            User.FindFirstValue(ClaimTypes.NameIdentifier),
            out var id)
            ? id
            : null;
    }

    public async Task<IActionResult> Index()
    {
        var userId = CurrentUserId();
        if (!userId.HasValue)
            return Challenge();

        var reports = await _context.Reports
            .AsNoTracking()
            .Include(r => r.TargetUser)
            .Include(r => r.Trade)
                .ThenInclude(t => t.Item)
            .Where(r => r.ReporterId == userId.Value)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return View(reports);
    }

    public async Task<IActionResult> Details(long id)
    {
        var userId = CurrentUserId();
        if (!userId.HasValue)
            return Challenge();

        var report = await _context.Reports
            .AsNoTracking()
            .Include(r => r.TargetUser)
            .Include(r => r.Trade)
                .ThenInclude(t => t.Item)
            .Include(r => r.Trade)
                .ThenInclude(t => t.Buyer)
            .Include(r => r.Trade)
                .ThenInclude(t => t.Seller)
            .Include(r => r.Penalties)
            .FirstOrDefaultAsync(r =>
                r.ReportId == id
                && r.ReporterId == userId.Value);

        return report == null
            ? NotFound()
            : View(report);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var userId = CurrentUserId();
        if (!userId.HasValue)
            return Challenge();

        var model = new DisputeCreateViewModel();
        await PopulateAvailableTradesAsync(model, userId.Value);

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DisputeCreateViewModel model)
    {
        var userId = CurrentUserId();
        if (!userId.HasValue)
            return Challenge();

        Trade? trade = null;

        if (!model.TradeId.HasValue)
        {
            ModelState.AddModelError(
                nameof(model.TradeId),
                "신고할 거래를 선택해 주세요.");
        }
        else
        {
            trade = await _context.Trades
                .Include(t => t.Item)
                .Include(t => t.Buyer)
                .Include(t => t.Seller)
                .FirstOrDefaultAsync(t =>
                    t.TradeId == model.TradeId.Value
                    && t.TradeStatus != "Completed"
                    && (t.BuyerId == userId.Value || t.SellerId == userId.Value));

            if (trade == null)
            {
                ModelState.AddModelError(
                    nameof(model.TradeId),
                    "선택한 거래를 찾을 수 없거나 이미 완료된 거래입니다.");
            }
        }

        ValidateEvidenceImage(model.EvidenceImage);

        if (!ModelState.IsValid)
        {
            await PopulateAvailableTradesAsync(model, userId.Value);
            return View(model);
        }

        if (trade == null)
        {
            await PopulateAvailableTradesAsync(model, userId.Value);
            ModelState.AddModelError(
                nameof(model.TradeId),
                "거래 정보를 확인할 수 없습니다.");
            return View(model);
        }

        var moderationResult =
            await _commentModerationService.CheckFieldsAsync(
                new string?[]
                {
                    model.Reason,
                    model.Description
                },
                HttpContext.RequestAborted
            );

        if (!moderationResult.IsAllowed)
        {
            await PopulateAvailableTradesAsync(model, userId.Value);

            ModelState.AddModelError(
                string.Empty,
                moderationResult.UserMessage
            );

            return View(model);
        }

        string? evidencePath = null;

        if (model.EvidenceImage is { Length: > 0 })
        {
            evidencePath = await SaveEvidenceImageAsync(model.EvidenceImage);
        }

        // 신고 대상은 선택한 거래에서 로그인 사용자의 반대편 이용자로 자동 지정한다.
        // 구매자는 판매자를, 판매자는 구매자를 신고하게 된다.
        var targetUserId = trade.BuyerId == userId.Value
            ? trade.SellerId
            : trade.BuyerId;

        var report = new Report
        {
            ReporterId = userId.Value,
            TargetUserId = targetUserId,
            ItemId = trade.ItemId,
            TradeId = trade.TradeId,
            AuctionId = trade.AuctionId,
            ReportType = "Trade",
            Reason = model.Reason.Trim(),
            Description = model.Description.Trim(),
            EvidenceUrl = evidencePath,
            ReportStatus = "Received",
            CreatedAt = DateTime.Now
        };

        _context.Reports.Add(report);
        await _context.SaveChangesAsync();

        TempData["BoardMessage"] =
            "거래 신고가 정상적으로 접수되었습니다. 운영진이 거래 정보와 증거 자료를 함께 검토합니다.";

        return RedirectToAction(
            nameof(Details),
            new { id = report.ReportId });
    }

    private async Task PopulateAvailableTradesAsync(
        DisputeCreateViewModel model,
        long userId)
    {
        var trades = await _context.Trades
            .AsNoTracking()
            .Include(t => t.Item)
            .Include(t => t.Buyer)
            .Include(t => t.Seller)
            .Where(t =>
                t.TradeStatus != "Completed"
                && (t.BuyerId == userId || t.SellerId == userId))
            .OrderByDescending(t => t.UpdatedAt ?? t.CreatedAt)
            .ToListAsync();

        model.AvailableTrades = trades
            .Select(t =>
            {
                var isBuyer = t.BuyerId == userId;
                var counterparty = isBuyer ? t.Seller : t.Buyer;

                return new DisputeTradeOptionViewModel
                {
                    TradeId = t.TradeId,
                    ItemName = t.Item?.ItemName ?? $"상품 #{t.ItemId}",
                    CounterpartyNickname = counterparty?.Nickname ?? "알 수 없음",
                    CounterpartyRole = isBuyer ? "판매자" : "구매자",
                    CurrentUserRole = isBuyer ? "구매자" : "판매자",
                    TradeStatus = t.TradeStatus,
                    TradeAmount = t.TradeAmount,
                    RequestedAt = t.RequestedAt,
                    DeliveredAt = t.DeliveredAt
                };
            })
            .ToList();
    }

    private void ValidateEvidenceImage(IFormFile? image)
    {
        if (image == null || image.Length == 0)
            return;

        if (image.Length > MaxEvidenceFileSize)
        {
            ModelState.AddModelError(
                nameof(DisputeCreateViewModel.EvidenceImage),
                "증거 이미지는 5MB 이하만 업로드할 수 있습니다.");
            return;
        }

        var extension = Path.GetExtension(image.FileName);

        if (!AllowedImageExtensions.Contains(extension)
            || !AllowedImageContentTypes.Contains(image.ContentType))
        {
            ModelState.AddModelError(
                nameof(DisputeCreateViewModel.EvidenceImage),
                "JPG, JPEG, PNG, WEBP 이미지 파일만 업로드할 수 있습니다.");
        }
    }

    private async Task<string> SaveEvidenceImageAsync(IFormFile image)
    {
        var extension = Path.GetExtension(image.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid():N}{extension}";

        var uploadDirectory = Path.Combine(
            _environment.WebRootPath,
            "uploads",
            "report-evidence");

        Directory.CreateDirectory(uploadDirectory);

        var physicalPath = Path.Combine(
            uploadDirectory,
            fileName);

        await using var stream = new FileStream(
            physicalPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None);

        await image.CopyToAsync(stream);

        return $"/uploads/report-evidence/{fileName}";
    }
}
