using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using SafeGG.Models;

namespace SafeGG.ViewModels;

public class BoardPostViewModel
{
    public long Id { get; set; }
    public string Category { get; set; } = "일반";
    public string Title { get; set; } = "";
    public string Content { get; set; } = "";
    public string Author { get; set; } = "SafeGG";
    public DateTime CreatedAt { get; set; }
    public int Views { get; set; }
    public bool IsPinned { get; set; }
    public string? Badge { get; set; }
}

public class BoardListViewModel
{
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    public string ActiveMenu { get; set; } = "";
    public string? WriteAction { get; set; }
    public string? WriteText { get; set; }
    public IReadOnlyList<BoardPostViewModel> Posts { get; set; } = Array.Empty<BoardPostViewModel>();
}

public class DisputeTradeOptionViewModel
{
    public long TradeId { get; set; }
    public string ItemName { get; set; } = "";
    public string CounterpartyNickname { get; set; } = "";
    public string CounterpartyRole { get; set; } = "";
    public string CurrentUserRole { get; set; } = "";
    public string TradeStatus { get; set; } = "";
    public long TradeAmount { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? DeliveredAt { get; set; }
}

public class DisputeCreateViewModel
{
    [Required(ErrorMessage = "신고할 거래를 선택해 주세요.")]
    [Display(Name = "신고할 거래")]
    public long? TradeId { get; set; }

    [Required(ErrorMessage = "신고 제목(사유)을 입력해 주세요.")]
    [StringLength(500)]
    [Display(Name = "신고 사유")]
    public string Reason { get; set; } = "";

    [Required(ErrorMessage = "상세 내용을 입력해 주세요.")]
    [Display(Name = "상세 내용")]
    public string Description { get; set; } = "";

    [Display(Name = "증거 이미지")]
    public IFormFile? EvidenceImage { get; set; }

    public IReadOnlyList<DisputeTradeOptionViewModel> AvailableTrades { get; set; }
        = Array.Empty<DisputeTradeOptionViewModel>();
}

public class RankingViewModel
{
    public IReadOnlyList<User> Users { get; set; } = Array.Empty<User>();
}
