using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoPartsWarehouse.Models
{
    public class POItem
    {
        [Key]
        public int POItemID { get; set; }

        [ForeignKey("PurchaseOrder")]
        public int PONumber { get; set; }
        public PurchaseOrder? PurchaseOrder { get; set; }

        [ForeignKey("Product")]
        public int ProductID { get; set; }
        public Product? Product { get; set; }

        public int QuantityOrdered { get; set; }
        public int QuantityReceived { get; set; } = 0;
    }
}
