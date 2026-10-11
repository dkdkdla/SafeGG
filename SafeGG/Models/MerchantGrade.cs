using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

[Index("GradeName", Name = "UQ_MerchantGrades_GradeName", IsUnique = true)]
public partial class MerchantGrade
{
    /// <summary>
    /// 각 상인 등급을 서로 구분하기 위해 부여하는 번호
    /// </summary>
    [Key]
    public int MerchantGradeId { get; set; }

    /// <summary>
    /// 화면에 표시되는 상인 등급 이름
    /// </summary>
    [StringLength(30)]
    public string GradeName { get; set; } = null!;

    /// <summary>
    /// 이 등급으로 올라가기 위해 필요한 최소 누적 거래금액
    /// </summary>
    public long MinimumTradeAmount { get; set; }

    /// <summary>
    /// 이 등급으로 올라가기 위해 필요한 최소 거래 완료 횟수
    /// </summary>
    public int MinimumCompletedTrades { get; set; }

    /// <summary>
    /// 등급 목록을 화면에 표시할 순서이며 숫자가 작을수록 먼저 표시
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// 현재 이 등급을 사용할 수 있는지 여부(1: 사용, 0: 사용 안 함)
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// 이 상인 등급 정보가 처음 등록된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    [InverseProperty("MerchantGrade")]
    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
