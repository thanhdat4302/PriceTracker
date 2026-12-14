using System.ComponentModel.DataAnnotations;

namespace PriceTracker.Models
{
    public class ProductLink
    {
        [Key]
        public int Id { get; set; }

        public int ProductId { get; set; }
        public Product Product { get; set; }

        public string StoreName { get; set; }
        public string Url { get; set; }

        // Bổ sung dòng này để liên kết với lịch sử giá
        public List<PriceHistory> PriceHistories { get; set; } = new List<PriceHistory>();
    }
}