using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace AutoPartsWarehouse.Models
{
    public class PurchaseOrder
    {
        [Key]
        public int PONumber { get; set; }

        [MaxLength(100)]
        public string? VendorName { get; set; }

        public DateTime OrderDate { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Pending";

        // Navigation
        public ICollection<POItem>? POItems { get; set; }
    }
}
