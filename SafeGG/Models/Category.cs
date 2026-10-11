using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

[Index("CategoryName", Name = "UQ_Categories_CategoryName", IsUnique = true)]
public partial class Category
{
    /// <summary>
    /// 각 상품 카테고리를 서로 구분하기 위해 부여하는 번호
    /// </summary>
    [Key]
    public int CategoryId { get; set; }

    /// <summary>
    /// 게임머니, 무기, 방어구, 스킨 등 상품을 나누는 분류 이름
    /// </summary>
    [StringLength(50)]
    public string CategoryName { get; set; } = null!;

    /// <summary>
    /// 이 카테고리에 어떤 상품이 포함되는지 설명하는 내용
    /// </summary>
    [StringLength(300)]
    public string? Description { get; set; }

    /// <summary>
    /// 카테고리 목록을 화면에 표시할 순서이며 숫자가 작을수록 먼저 표시
    /// </summary>
    public int DisplayOrder { get; set; }

    /// <summary>
    /// 상품 등록과 검색에서 이 카테고리를 사용할 수 있는지 여부
    /// </summary>
    public bool IsActive { get; set; }

    /// <summary>
    /// 카테고리 정보가 처음 등록된 날짜와 시간
    /// </summary>
    [Precision(0)]
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// 판매자가 상품 사진을 올리지 않았을 때 대신 표시할 카테고리 기본 이미지 위치
    /// </summary>
    [StringLength(500)]
    public string DefaultImagePath { get; set; } = null!;

    [InverseProperty("Category")]
    public virtual ICollection<Item> Items { get; set; } = new List<Item>();
}
