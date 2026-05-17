using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoPartsWarehouse.Models
{
    public class Inventory
    {
        [Key]
        public int InventoryID { get; set; }

        [ForeignKey("Product")]
        public int ProductID { get; set; }
        public Product? Product { get; set; }

        [ForeignKey("WarehouseLocation")]
        public int LocationID { get; set; }
        public WarehouseLocation? WarehouseLocation { get; set; }

        public int QuantityOnHand { get; set; }

        public DateTime LastUpdated { get; set; } = DateTime.Now;
    }
}
