using Microsoft.EntityFrameworkCore;
using PriceTracker.Models;

namespace PriceTracker.Services
{
    public class PriceCollectorBackgroundService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<PriceCollectorBackgroundService> _logger;

        public PriceCollectorBackgroundService(
            IServiceProvider serviceProvider,
            ILogger<PriceCollectorBackgroundService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Фоновая служба сбора цен запущена.");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    using var scope = _serviceProvider.CreateScope();
                    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                    var scraper = scope.ServiceProvider.GetRequiredService<PriceScraperService>();

                    var links = await context.ProductLinks
                        .Include(l => l.Product)
                        .ToListAsync(stoppingToken);

                    string logPath = Path.Combine(Directory.GetCurrentDirectory(), "scraper_logs.txt");

                    foreach (var link in links)
                    {
                        var (price, error) = await scraper.ScrapePriceAsync(
                            link.Url, link.StoreName, link.Product?.Name ?? "");

                        if (price.HasValue && error == null)
                        {
                            context.PriceHistories.Add(new PriceHistory
                            {
                                ProductLinkId = link.Id,
                                Price = price.Value,
                                CollectedAt = DateTime.Now
                            });
                            LogHelper.Write(logPath,
                                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] АВТО-СБОР | Магазин: {link.StoreName} | Цена: {price.Value} руб.");
                        }
                        else
                        {
                            LogHelper.Write(logPath,
                                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] АВТО-ОШИБКА | Магазин: {link.StoreName} | Причина: {error}");
                        }
                    }

                    await context.SaveChangesAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка в фоновой службе сбора цен");
                }

                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }
    }
}