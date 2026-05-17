using System.ComponentModel.DataAnnotations;

namespace AutoPartsWarehouse.Models
{
    public class WarehouseLocation
    {
        [Key]
        public int LocationID { get; set; }

        [Required]
        [MaxLength(20)]
        public string LocationCode { get; set; } = string.Empty;

        [MaxLength(10)]
        public string? Aisle { get; set; }

        [MaxLength(10)]
        public string? Shelf { get; set; }

        [MaxLength(10)]
        public string? Bin { get; set; }

        // Navigation
        public ICollection<Inventory>? Inventory { get; set; }
    }
}
