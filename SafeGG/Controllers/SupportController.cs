using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.Models;
using SafeGG.Services;
using SafeGG.ViewModels;
using System.Security.Claims;

namespace SafeGG.Controllers;

public class SupportController : Controller
{
    private static readonly HashSet<string> AllowedCategories = new(StringComparer.Ordinal)
    {
        "거래", "경매", "포인트", "계정", "신고/제재", "기타"
    };

    private static readonly List<BoardPostViewModel> Posts = new()
    {
        new() { Id = 1, Category = "FAQ", Title = "거래 중 문제가 발생했을 때 어떻게 해야 하나요?", Content = "거래 상세 화면의 기록을 확인한 뒤 신고 접수 메뉴에서 상황과 증거 자료를 함께 제출해 주세요. 운영진이 접수 순서대로 확인합니다.", Author = "운영팀", CreatedAt = new DateTime(2026, 9, 10), Views = 128, IsPinned = true },
        new() { Id = 2, Category = "FAQ", Title = "포인트 충전 내역은 어디에서 확인하나요?", Content = "마이페이지의 포인트 내역 메뉴에서 충전, 사용, 동결 및 반환 내역을 확인할 수 있습니다.", Author = "운영팀", CreatedAt = new DateTime(2026, 9, 8), Views = 94, IsPinned = true },
        new() { Id = 3, Category = "이용안내", Title = "아이템 거래 전 판매자 신뢰도를 확인해 주세요.", Content = "판매자 프로필의 SAFE 신뢰도와 상인 등급을 확인하고 거래 단계 기록을 통해 진행 상태를 확인하는 것을 권장합니다.", Author = "운영팀", CreatedAt = new DateTime(2026, 9, 5), Views = 76 },
        new() { Id = 4, Category = "FAQ", Title = "경매 보증금은 언제 반환되나요?", Content = "낙찰받지 못한 참여자의 보증금은 경매 종료 처리 후 반환됩니다. 낙찰자는 거래 완료 조건에 따라 반환됩니다.", Author = "운영팀", CreatedAt = new DateTime(2026, 9, 2), Views = 63 }
    };

    private readonly SafeGGDbContext _context;
    private readonly CommentModerationService _commentModerationService;

    public SupportController(
        SafeGGDbContext context,
        CommentModerationService commentModerationService)
    {
        _context = context;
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

    public IActionResult Index()
    {
        return View(new BoardListViewModel
        {
            Title = "고객센터",
            Description = "자주 묻는 질문을 확인하거나 1:1 문의를 접수할 수 있습니다.",
            ActiveMenu = "support",
            Posts = Posts
        });
    }

    public IActionResult Details(long id)
    {
        var post = Posts.FirstOrDefault(p => p.Id == id);
        return post == null
            ? NotFound()
            : View("~/Views/Shared/BoardDetails.cshtml", post);
    }

    [Authorize]
    public async Task<IActionResult> MyInquiries()
    {
        var userId = CurrentUserId();
        if (!userId.HasValue)
            return Challenge();

        var inquiries = await _context.SupportInquiries
            .AsNoTracking()
            .Where(i => i.UserId == userId.Value)
            .OrderByDescending(i => i.CreatedAt)
            .ToListAsync();

        return View(inquiries);
    }

    [Authorize]
    public async Task<IActionResult> InquiryDetails(long id)
    {
        var userId = CurrentUserId();
        if (!userId.HasValue)
            return Challenge();

        var isAdmin = User.IsInRole("Admin");

        var inquiry = await _context.SupportInquiries
            .AsNoTracking()
            .Include(i => i.User)
            .Include(i => i.AnsweredByUser)
            .FirstOrDefaultAsync(i =>
                i.InquiryId == id
                && (isAdmin || i.UserId == userId.Value));

        return inquiry == null
            ? NotFound()
            : View(inquiry);
    }

    [Authorize]
    [HttpGet]
    public IActionResult Create()
    {
        return View(new SupportInquiryCreateViewModel());
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SupportInquiryCreateViewModel model)
    {
        var userId = CurrentUserId();
        if (!userId.HasValue)
            return Challenge();

        if (!AllowedCategories.Contains(model.Category ?? ""))
        {
            ModelState.AddModelError(
                nameof(model.Category),
                "올바른 문의 유형을 선택해 주세요.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var moderationResult =
            await _commentModerationService.CheckFieldsAsync(
                new string?[]
                {
                    model.Title,
                    model.Content
                },
                HttpContext.RequestAborted
            );

        if (!moderationResult.IsAllowed)
        {
            ModelState.AddModelError(
                string.Empty,
                moderationResult.UserMessage
            );

            return View(model);
        }

        var inquiry = new SupportInquiry
        {
            UserId = userId.Value,
            Category = model.Category.Trim(),
            Title = model.Title.Trim(),
            Content = model.Content.Trim(),
            Status = "Received",
            CreatedAt = DateTime.Now
        };

        _context.SupportInquiries.Add(inquiry);
        await _context.SaveChangesAsync();

        TempData["BoardMessage"] = "문의가 정상적으로 접수되었습니다.";

        return RedirectToAction(
            nameof(InquiryDetails),
            new { id = inquiry.InquiryId });
    }

    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AdminInquiries()
    {
        var inquiries = await _context.SupportInquiries
            .AsNoTracking()
            .Include(i => i.User)
            .OrderBy(i => i.Status == "Completed")
            .ThenByDescending(i => i.CreatedAt)
            .ToListAsync();

        return View(inquiries);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> Answer(long id)
    {
        var inquiry = await _context.SupportInquiries
            .AsNoTracking()
            .Include(i => i.User)
            .FirstOrDefaultAsync(i => i.InquiryId == id);

        if (inquiry == null)
            return NotFound();

        return View(new SupportInquiryAnswerViewModel
        {
            InquiryId = inquiry.InquiryId,
            UserNickname = inquiry.User.Nickname,
            Category = inquiry.Category,
            Title = inquiry.Title,
            Content = inquiry.Content,
            CreatedAt = inquiry.CreatedAt,
            Answer = inquiry.Answer ?? ""
        });
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Answer(SupportInquiryAnswerViewModel model)
    {
        var adminId = CurrentUserId();
        if (!adminId.HasValue)
            return Challenge();

        var inquiry = await _context.SupportInquiries
            .Include(i => i.User)
            .FirstOrDefaultAsync(i => i.InquiryId == model.InquiryId);

        if (inquiry == null)
            return NotFound();

        if (!ModelState.IsValid)
        {
            model.UserNickname = inquiry.User.Nickname;
            model.Category = inquiry.Category;
            model.Title = inquiry.Title;
            model.Content = inquiry.Content;
            model.CreatedAt = inquiry.CreatedAt;
            return View(model);
        }

        inquiry.Answer = model.Answer.Trim();
        inquiry.Status = "Completed";
        inquiry.AnsweredByUserId = adminId.Value;
        inquiry.AnsweredAt = DateTime.Now;
        inquiry.UpdatedAt = DateTime.Now;

        await _context.SaveChangesAsync();

        TempData["BoardMessage"] = "문의 답변이 등록되었습니다.";

        return RedirectToAction(
            nameof(InquiryDetails),
            new { id = inquiry.InquiryId });
    }
}
