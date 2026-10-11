using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;
using SafeGG.ViewModels;

namespace SafeGG.Controllers;

public class RankingController : Controller
{
    private readonly SafeGGDbContext _context;
    public RankingController(SafeGGDbContext context) => _context = context;

    public async Task<IActionResult> Index()
    {
        var users = await _context.Users
            .AsNoTracking()
            .Include(u => u.MerchantGrade)
            .Where(u => u.UserStatus == "Active")
            .OrderByDescending(u => u.TrustScore)
            .ThenBy(u => u.Nickname)
            .Take(100)
            .ToListAsync();

        return View(new RankingViewModel { Users = users });
    }
}
