using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoPartsWarehouse.Models
{
    public class Product
    {
        [Key]
        public int ProductID { get; set; }

        [Required]
        [MaxLength(50)]
        public string SKU { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(50)]
        public string? Category { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        public int ReorderLevel { get; set; } = 10;

        // Navigation properties
        public ICollection<Inventory>? Inventory { get; set; }
        public ICollection<OrderItem>? OrderItems { get; set; }
        public ICollection<POItem>? POItems { get; set; }
        public ICollection<PendingStocking>? PendingStocking { get; set; }
    }
}
