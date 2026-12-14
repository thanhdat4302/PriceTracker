using System.ComponentModel.DataAnnotations;

namespace PriceTracker.Models
{
    public class PriceHistory
    {
        [Key]
        public int Id { get; set; }
        public int ProductLinkId { get; set; }
        public ProductLink ProductLink { get; set; }
        public decimal Price { get; set; }        // Зафиксированная цена
        public DateTime CollectedAt { get; set; } // Дата и время сбора
    }
}