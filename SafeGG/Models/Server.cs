using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

[Index("GameId", "ServerName", Name = "UQ_Servers_GameId_ServerName", IsUnique = true)]
public partial class Server
{
    /// <summary>
    /// 각 게임 서버를 서로 구분하기 위해 부여하는 번호
    /// </summary>
    [Key]
    public int ServerId { get; set; }

    /// <summary>
    /// 이 서버가 어느 게임에 속하는지 Games 테이블과 연결하는 게임 번호
    /// </summary>
    public int GameId { get; set; }

    /// <summary>
    /// 게임 안에서 실제로 사용하는 서버 이름
    /// </summary>
    [StringLength(100)]
    public string ServerName { get; set; } = null!;

    /// <summary>
    /// 상품 등록 시 이 서버를 선택할 수 있는지 여부
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// 서버 정보가 처음 등록된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    [ForeignKey("GameId")]
    [InverseProperty("Servers")]
    public virtual Game Game { get; set; } = null!;

    [InverseProperty("Server")]
    public virtual ICollection<Item> Items { get; set; } = new List<Item>();
}
