namespace SafeGG.ViewModels;

public class HomeIndexViewModel
{
    // 메인 화면 상단 게임 필터 버튼 목록
    public List<HomeGameViewModel> Games { get; set; } = new();

    // null이면 "전체"가 선택된 상태
    public int? SelectedGameId { get; set; }
    public string? SelectedGameName { get; set; }

    // 전체일 때는 인기 상품 5개, 게임 선택 시에는 해당 게임의 전체 판매 상품
    public List<HomePopularItemViewModel> PopularItems { get; set; } = new();
}

public class HomeGameViewModel
{
    public int GameId { get; set; }
    public string GameName { get; set; } = "-";
}

public class HomePopularItemViewModel
{
    public long ItemId { get; set; }
    public long? AuctionId { get; set; }
    public string SaleType { get; set; } = "FixedPrice";
    public string GameName { get; set; } = "-";
    public string ItemName { get; set; } = "-";
    public string CategoryName { get; set; } = "기타";
    public string ImagePath { get; set; } = "/images/categories/other.png";
    public int Quantity { get; set; }
    public long DisplayPrice { get; set; }
    public string SellerNickname { get; set; } = "-";
    public string MerchantGradeName { get; set; } = "일반상인";
    public int TrustScore { get; set; }
    public DateTime CreatedAt { get; set; }
}
