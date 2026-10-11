using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SafeGG.Models;

public partial class TradeDifficultyRule
{
    [Key]
    public long RuleId { get; set; }

    public int GameId { get; set; }

    [StringLength(20)]
    public string DifficultyName { get; set; } = null!;

    public int LevelOrder { get; set; }

    public long MinAmount { get; set; }

    public long? MaxAmount { get; set; }

    [Precision(0)]
    public DateTime CreatedAt { get; set; }
}