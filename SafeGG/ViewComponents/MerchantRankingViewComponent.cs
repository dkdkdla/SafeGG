using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;

namespace SafeGG.ViewComponents;

public class MerchantRankingViewComponent : ViewComponent
{
    private readonly SafeGGDbContext _context;

    public MerchantRankingViewComponent(SafeGGDbContext context)
    {
        _context = context;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var users = await _context.Users
            .AsNoTracking()
            .Include(u => u.MerchantGrade)
            .Where(u => u.UserStatus == "Active")
            .OrderByDescending(u => u.TrustScore)
            .ThenBy(u => u.Nickname)
            .Take(7)
            .ToListAsync();

        return View(users);
    }
}