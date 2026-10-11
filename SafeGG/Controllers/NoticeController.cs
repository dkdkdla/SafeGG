using Microsoft.AspNetCore.Mvc;
using SafeGG.ViewModels;

namespace SafeGG.Controllers;

public class NoticeController : Controller
{
    private static readonly List<BoardPostViewModel> Posts = new()
    {
        new() { Id = 1, Category = "공지", Title = "SafeGG 서비스 이용 안내", Content = "SafeGG는 거래 단계 기록, 신뢰도, 경매 보증금 제도를 통해 보다 안전한 게임 자산 거래 환경을 제공합니다. 거래 전 상대방의 프로필과 거래 조건을 반드시 확인해 주세요.", Author = "SafeGG", CreatedAt = new DateTime(2026, 9, 12), Views = 241, IsPinned = true, Badge = "중요" },
        new() { Id = 2, Category = "공지", Title = "신고 및 제재 현황 메뉴가 개편되었습니다.", Content = "신고 접수 내역과 공개 제재 현황을 게시판 형태로 보다 쉽게 확인할 수 있도록 화면을 개편했습니다.", Author = "SafeGG", CreatedAt = new DateTime(2026, 9, 11), Views = 182, IsPinned = true },
        new() { Id = 3, Category = "이벤트", Title = "신뢰 거래 장려 이벤트 안내", Content = "안전한 거래 습관을 장려하기 위한 이벤트가 준비 중입니다. 세부 일정과 참여 방법은 추후 공지를 통해 안내하겠습니다.", Author = "이벤트팀", CreatedAt = new DateTime(2026, 9, 7), Views = 155, Badge = "EVENT" },
        new() { Id = 4, Category = "점검", Title = "정기 점검 안내", Content = "서비스 안정화를 위한 정기 점검 시 일부 기능 이용이 제한될 수 있습니다. 점검 일정은 확정 후 다시 안내하겠습니다.", Author = "운영팀", CreatedAt = new DateTime(2026, 9, 1), Views = 101 }
    };

    public IActionResult Index()
    {
        return View(new BoardListViewModel
        {
            Title = "이벤트 / 공지",
            Description = "SafeGG의 주요 공지, 서비스 변경사항 및 이벤트 소식을 확인하세요.",
            ActiveMenu = "notice",
            Posts = Posts
        });
    }

    public IActionResult Details(long id)
    {
        var post = Posts.FirstOrDefault(p => p.Id == id);
        return post == null ? NotFound() : View("~/Views/Shared/BoardDetails.cshtml", post);
    }
}
