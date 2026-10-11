using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;

namespace SafeGG.Controllers;

public class ReportsController : Controller
{
    private readonly SafeGGDbContext _context;

    public ReportsController(SafeGGDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var penalties = await _context.Penalties
            .AsNoTracking()
            .Include(p => p.User)
            .Where(p => p.IsPublic)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return View(penalties);
    }

    public async Task<IActionResult> Details(long id)
    {
        var penalty = await _context.Penalties
            .AsNoTracking()
            .Include(p => p.User)
            .FirstOrDefaultAsync(p => p.PenaltyId == id && p.IsPublic);

        return penalty == null ? NotFound() : View(penalty);
    }
}
