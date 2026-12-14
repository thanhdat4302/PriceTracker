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
                    using (var scope = _serviceProvider.CreateScope())
                    {
                        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                        var scraper = scope.ServiceProvider.GetRequiredService<PriceScraperService>();

                        var links = await context.ProductLinks.ToListAsync(stoppingToken);
                        string logPath = Path.Combine(Directory.GetCurrentDirectory(), "scraper_logs.txt");

                        foreach (var link in links)
                        {
                            var price = await scraper.ScrapePriceAsync(link.Url);
                            if (price.HasValue)
                            {
                                context.PriceHistories.Add(new PriceHistory
                                {
                                    ProductLinkId = link.Id,
                                    Price = price.Value,
                                    CollectedAt = DateTime.Now
                                });
                                System.IO.File.AppendAllText(logPath,
                                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] АВТО-СБОР | Магазин: {link.StoreName} | Цена: {price.Value} руб.\n");
                            }
                        }
                        await context.SaveChangesAsync(stoppingToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Ошибка в фоновой службе сбора цен");
                }

                // Chạy mỗi 1 giờ (có thể đổi thành TimeSpan.FromMinutes(1) để test)
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }
    }
}   