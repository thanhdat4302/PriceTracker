using HtmlAgilityPack;
using System.Globalization;
using System.Text.RegularExpressions;

namespace PriceTracker.Services
{
    public class PriceScraperService
    {
        private readonly HttpClient _httpClient;

        public PriceScraperService()
        {
            var handler = new HttpClientHandler();
            // Bỏ qua kiểm tra chứng chỉ SSL (dùng cho localhost/demo)
            handler.ServerCertificateCustomValidationCallback =
                (message, cert, chain, errors) => true;

            _httpClient = new HttpClient(handler);
            _httpClient.DefaultRequestHeaders.Add("User-Agent",
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0.0.0 Safari/537.36");
            _httpClient.Timeout = TimeSpan.FromSeconds(30);
        }

        /// <summary>
        /// Возвращает цену и текст ошибки (если не удалось).
        /// НИКОГДА не генерирует случайные значения.
        /// </summary>
        public async Task<(decimal? Price, string? Error)> ScrapePriceAsync(
            string url, string storeName, string expectedProductName)
        {
            string html;
            try
            {
                var response = await _httpClient.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                    return (null, $"HTTP {(int)response.StatusCode}");

                html = await response.Content.ReadAsStringAsync();
            }
            catch (TaskCanceledException)
            {
                return (null, "Таймаут загрузки страницы");
            }
            catch (HttpRequestException ex)
            {
                return (null, $"Ошибка сети: {ex.Message}");
            }
            catch (Exception ex)
            {
                return (null, $"Ошибка загрузки: {ex.Message}");
            }

            if (string.IsNullOrWhiteSpace(html))
                return (null, "Пустой HTML-ответ");

            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            if (!IsProductMatch(doc, expectedProductName))
                return (null, $"Товар на странице не соответствует «{expectedProductName}»");

            decimal? price = storeName.ToLower() switch
            {
                "смеситель96" => ParseBySelectors(doc,
                    "//span[contains(@class,'price')]",
                    "//div[contains(@class,'price')]",
                    "//meta[@itemprop='price']/@content"),
                "сантехника-онлайн" => ParseBySelectors(doc,
                    "//span[@data-price]",
                    "//meta[@itemprop='price']/@content",
                    "//div[contains(@class,'product-price')]"),
                "водопарад" => ParseBySelectors(doc,
                    "//div[contains(@class,'product-price')]",
                    "//span[contains(@class,'price')]",
                    "//meta[@itemprop='price']/@content"),
                _ => ParseGeneric(doc)
            };

            if (price == null)
                return (null, "Цена не найдена на странице");

            return (price, null);
        }

        private decimal? ParseBySelectors(HtmlDocument doc, params string[] xpaths)
        {
            foreach (var xpath in xpaths)
            {
                var nodes = doc.DocumentNode.SelectNodes(xpath);
                if (nodes == null) continue;
                foreach (var node in nodes)
                {
                    string text = node.Name == "meta"
                        ? node.GetAttributeValue("content", "")
                        : node.InnerText;
                    if (TryParsePrice(text, out decimal p))
                        return p;
                }
            }
            return null;
        }

        private decimal? ParseGeneric(HtmlDocument doc)
        {
            var jsonLd = doc.DocumentNode.SelectSingleNode("//script[@type='application/ld+json']");
            if (jsonLd != null)
            {
                var m = Regex.Match(jsonLd.InnerText, @"""price""\s*:\s*""?(\d+(?:\.\d+)?)""?");
                if (m.Success && decimal.TryParse(m.Groups[1].Value,
                        NumberStyles.Any, CultureInfo.InvariantCulture, out decimal p))
                    return p;
            }

            var meta = doc.DocumentNode.SelectSingleNode("//meta[@property='product:price:amount']/@content");
            if (meta != null && TryParsePrice(meta.GetAttributeValue("content", ""), out decimal p2))
                return p2;

            return null;
        }

        private bool IsProductMatch(HtmlDocument doc, string expectedName)
        {
            if (string.IsNullOrWhiteSpace(expectedName)) return true;

            var keywords = expectedName
                .ToLower()
                .Split(new[] { ' ', ',', '-', '(', ')' }, StringSplitOptions.RemoveEmptyEntries)
                .Where(w => w.Length >= 4)
                .ToList();

            if (!keywords.Any()) return true;

            string title = doc.DocumentNode.SelectSingleNode("//title")?.InnerText?.ToLower() ?? "";
            string h1 = doc.DocumentNode.SelectSingleNode("//h1")?.InnerText?.ToLower() ?? "";
            string pageText = title + " " + h1;

            return keywords.Any(k => pageText.Contains(k));
        }

        private bool TryParsePrice(string text, out decimal price)
        {
            price = 0;
            if (string.IsNullOrWhiteSpace(text)) return false;

            var clean = Regex.Replace(text, @"[^\d.,]", "");
            clean = clean.Replace(",", ".");

            var firstDot = clean.IndexOf('.');
            if (firstDot >= 0)
                clean = clean.Substring(0, firstDot + 1)
                        + clean.Substring(firstDot + 1).Replace(".", "");

            if (decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out price)
                && price > 0)
                return true;

            return false;
        }
    }
}