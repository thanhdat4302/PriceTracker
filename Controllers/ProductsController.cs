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
                _context.Products.Add(product);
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
            var links = await _context.ProductLinks
                .Include(l => l.Product)
                .ToListAsync();

            string logPath = Path.Combine(Directory.GetCurrentDirectory(), "scraper_logs.txt");
            int success = 0, fail = 0;

            foreach (var link in links)
            {
                var (price, error) = await _scraper.ScrapePriceAsync(
                    link.Url, link.StoreName, link.Product?.Name ?? "");

                if (price.HasValue && error == null)
                {
                    _context.PriceHistories.Add(new PriceHistory
                    {
                        ProductLinkId = link.Id,
                        Price = price.Value,
                        CollectedAt = DateTime.Now
                    });
                    success++;
                    LogHelper.Write(logPath,
                        $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] УСПЕХ | Магазин: {link.StoreName} | Товар: {link.Product?.Name} | Цена: {price.Value} руб.");
                }
                else
                {
                    fail++;
                    LogHelper.Write(logPath,
                        $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ОШИБКА | Магазин: {link.StoreName} | Товар: {link.Product?.Name} | URL: {link.Url} | Причина: {error}");
                }
            }

            await _context.SaveChangesAsync();
            LogHelper.Write(logPath,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ЗАВЕРШЕНО | Успешно: {success} | Ошибок: {fail}");

            TempData["Message"] = $"Сбор цен завершен! Успешно: {success}, Ошибок: {fail}";
            return RedirectToAction(nameof(Index));
        }
    }
}