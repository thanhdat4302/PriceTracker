using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PriceTracker.Models;
using PriceTracker.Services;
using System.IO;

namespace PriceTracker.Controllers
{
    public class ProductsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly PriceScraperService _scraper;

        public ProductsController(AppDbContext context, PriceScraperService scraper)
        {
            _context = context;
            _scraper = scraper;
        }

        // GET: /Products
        public async Task<IActionResult> Index()
        {
            var products = await _context.Products
                .Include(p => p.ProductLinks)
                .ThenInclude(pl => pl.PriceHistories)
                .ToListAsync();
            return View(products);
        }

        // GET: /Products/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: /Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product)
        {
            if (ModelState.IsValid)
            {
                _context.Add(product);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(product);
        }

        // GET: /Products/AddLink?productId=1
        public async Task<IActionResult> AddLink(int productId)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null) return NotFound();

            ViewBag.ProductName = product.Name;
            ViewBag.ProductId = productId;
            return View(new ProductLink { ProductId = productId });
        }
        // POST: /Products/AddLink
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddLink(ProductLink link)
        {
            // Bỏ qua kiểm tra đối tượng Product vì nó được nạp từ DB, không gửi từ form
            ModelState.Remove("Product");

            if (ModelState.IsValid)
            {
                _context.ProductLinks.Add(link);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(link);
        }

        // POST: /Products/CollectPrices
        [HttpPost]
        public async Task<IActionResult> CollectPrices()
        {
            var links = await _context.ProductLinks.ToListAsync();
            string logPath = Path.Combine(Directory.GetCurrentDirectory(), "scraper_logs.txt");

            int successCount = 0;
            int failCount = 0;

            foreach (var link in links)
            {
                var price = await _scraper.ScrapePriceAsync(link.Url);

                if (price.HasValue)
                {
                    var history = new PriceHistory
                    {
                        ProductLinkId = link.Id,
                        Price = price.Value,
                        CollectedAt = DateTime.Now
                    };
                    _context.PriceHistories.Add(history);
                    successCount++;

                    System.IO.File.AppendAllText(logPath,
                        $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] УСПЕХ | Магазин: {link.StoreName} | URL: {link.Url} | Цена: {price.Value} руб.\n");
                }
                else
                {
                    failCount++;
                    System.IO.File.AppendAllText(logPath,
                        $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ОШИБКА | Магазин: {link.StoreName} | URL: {link.Url} | Не удалось получить цену.\n");
                }
            }

            await _context.SaveChangesAsync();

            System.IO.File.AppendAllText(logPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ЗАВЕРШЕНО | Успешно: {successCount} | Ошибок: {failCount}\n");

            TempData["Message"] = $"Сбор цен завершен! Успешно: {successCount}, Ошибок: {failCount}";
            return RedirectToAction(nameof(Index));
        }
    }
}