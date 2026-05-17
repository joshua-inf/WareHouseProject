using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoPartsWarehouse.Models
{
    public class PendingStocking
    {
        [Key]
        public int PendingID { get; set; }

        [MaxLength(20)]
        public string? SourceType { get; set; } // Vendor, Return, Cancellation

        [ForeignKey("Product")]
        public int ProductID { get; set; }
        public Product? Product { get; set; }

        public int Quantity { get; set; }

        [ForeignKey("WarehouseLocation")]
        public int? LocationID { get; set; } // Null until assigned
        public WarehouseLocation? WarehouseLocation { get; set; }
    }
}
