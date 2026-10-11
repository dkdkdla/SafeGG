using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

[Index("GameName", Name = "UQ_Games_GameName", IsUnique = true)]
public partial class Game
{
    /// <summary>
    /// 각 게임을 서로 구분하기 위해 부여하는 게임 번호
    /// </summary>
    [Key]
    public int GameId { get; set; }

    /// <summary>
    /// 플랫폼에서 아이템 거래를 지원하는 게임 이름
    /// </summary>
    [StringLength(100)]
    public string GameName { get; set; } = null!;

    /// <summary>
    /// 게임 목록과 메인 화면에 표시할 대표 이미지의 저장 위치 또는 인터넷 주소
    /// </summary>
    [StringLength(500)]
    public string? GameImageUrl { get; set; }

    /// <summary>
    /// 해당 게임에 대한 간단한 소개나 거래 안내 내용
    /// </summary>
    [StringLength(500)]
    public string? Description { get; set; }

    /// <summary>
    /// 메인 화면의 인기 게임 영역에 표시할지 여부(1: 표시, 0: 표시 안 함)
    /// </summary>
    public bool IsPopular { get; set; }

    /// <summary>
    /// 게임 목록을 화면에 표시할 순서이며 숫자가 작을수록 먼저 표시
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// 현재 이 게임의 상품을 등록하고 조회할 수 있는지 여부
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// 게임 정보가 처음 등록된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 게임 정보가 마지막으로 변경된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime? UpdatedAt { get; set; }

    [InverseProperty("Game")]
    public virtual ICollection<Item> Items { get; set; } = new List<Item>();

    [InverseProperty("Game")]
    public virtual ICollection<Server> Servers { get; set; } = new List<Server>();
}
