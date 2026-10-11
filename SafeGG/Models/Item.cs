using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

public partial class Item
{
    /// <summary>
    /// 각 판매 게시글을 서로 구분하기 위해 부여하는 상품 번호
    /// </summary>
    [Key]
    public long ItemId { get; set; }

    /// <summary>
    /// 상품을 등록한 판매자가 누구인지 Users 테이블과 연결하는 회원 번호
    /// </summary>
    public long SellerId { get; set; }

    /// <summary>
    /// 이 상품이 어느 게임의 상품인지 Games 테이블과 연결하는 게임 번호
    /// </summary>
    public int GameId { get; set; }

    /// <summary>
    /// 이 상품이 게임머니, 무기 등 어떤 종류인지 Categories 테이블과 연결하는 번호
    /// </summary>
    public int CategoryId { get; set; }

    /// <summary>
    /// 이 상품을 어느 게임 서버에서 거래하는지 Servers 테이블과 연결하는 번호
    /// </summary>
    public int? ServerId { get; set; }

    /// <summary>
    /// 판매자가 거래하려는 게임 아이템의 이름
    /// </summary>
    [StringLength(200)]
    public string ItemName { get; set; } = null!;

    /// <summary>
    /// 판매자가 작성한 상품 상태, 전달 방법 등 자세한 설명
    /// </summary>
    public string Description { get; set; } = null!;

    /// <summary>
    /// 일반 판매 방식일 때 구매자가 지불해야 하는 상품 가격
    /// </summary>
    public long? Price { get; set; }

    /// <summary>
    /// 판매하려는 아이템이나 게임머니의 수량
    /// </summary>
    public int Quantity { get; set; }

    /// <summary>
    /// 정해진 가격으로 판매하는지 경매로 판매하는지 구분하는 값
    /// </summary>
    [StringLength(20)]
    public string SaleType { get; set; } = null!;

    /// <summary>
    /// 상품이 판매 중, 거래 중, 판매 완료, 취소 또는 숨김 상태인지 나타내는 값
    /// </summary>
    [StringLength(20)]
    public string ItemStatus { get; set; } = null!;

    /// <summary>
    /// 이 상품 상세 페이지를 이용자가 조회한 횟수
    /// </summary>
    public int ViewCount { get; set; }

    /// <summary>
    /// 판매 게시글이 처음 등록된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 상품 정보가 마지막으로 변경된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? UpdatedAt { get; set; }

    /// <summary>
    /// 상품을 실제로 지우지 않고 삭제된 것으로 처리한 날짜와 시간이며 삭제되지 않았으면 비워둠
    /// </summary>
    [Precision(0)]
    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// 판매자가 올린 이미지 또는 카테고리 기본 이미지의 저장 위치
    /// </summary>
    [StringLength(500)]
    public string? ImagePath { get; set; }

    [InverseProperty("Item")]
    public virtual Auction? Auction { get; set; }

    [ForeignKey("CategoryId")]
    [InverseProperty("Items")]
    public virtual Category Category { get; set; } = null!;

    [ForeignKey("GameId")]
    [InverseProperty("Items")]
    public virtual Game Game { get; set; } = null!;

    [InverseProperty("Item")]
    public virtual ICollection<Report> Reports { get; set; } = new List<Report>();

    [InverseProperty("Item")]
    public virtual ICollection<ItemComment> ItemComments { get; set; } = new List<ItemComment>();

    [ForeignKey("SellerId")]
    [InverseProperty("Items")]
    public virtual User Seller { get; set; } = null!;

    [ForeignKey("ServerId")]
    [InverseProperty("Items")]
    public virtual Server? Server { get; set; }

    [InverseProperty("Item")]
    public virtual ICollection<Trade> Trades { get; set; } = new List<Trade>();
}
