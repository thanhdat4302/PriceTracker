using System.ComponentModel.DataAnnotations;

namespace PriceTracker.Models
{
    public class Product
    {
        [Key]
        public int Id { get; set; }
        public string Name { get; set; }

        public List<ProductLink> ProductLinks { get; set; } = new List<ProductLink>();
    }
}