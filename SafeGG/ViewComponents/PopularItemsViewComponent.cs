using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SafeGG.Data;

namespace SafeGG.ViewComponents
{
    public class PopularItemRow
    {
        public long ItemId { get; set; }
        public string ItemName { get; set; } = "";
        public string GameName { get; set; } = "";
        public int ViewCount { get; set; }
    }

    public class PopularItemsViewComponent : ViewComponent
    {
        private readonly SafeGGDbContext _context;

        public PopularItemsViewComponent(SafeGGDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var items = await _context.Items
                .AsNoTracking()
                .Where(i =>
                    i.DeletedAt == null &&
                    i.ItemStatus == "OnSale" &&
                    i.SaleType == "FixedPrice")
                .OrderByDescending(i => i.ViewCount)
                .ThenByDescending(i => i.CreatedAt)
                .Take(5)
                .Select(i => new PopularItemRow
                {
                    ItemId = i.ItemId,
                    ItemName = i.ItemName,
                    GameName = i.Game.GameName,
                    ViewCount = i.ViewCount
                })
                .ToListAsync();

            return View(items);
        }
    }
}
