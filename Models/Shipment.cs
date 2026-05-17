using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoPartsWarehouse.Models
{
    public class Shipment
    {
        [Key]
        public int ShipmentID { get; set; }

        [ForeignKey("CustomerOrder")]
        public int OrderID { get; set; }
        public CustomerOrder? CustomerOrder { get; set; }

        [MaxLength(50)]
        public string? Carrier { get; set; }

        [MaxLength(100)]
        public string? TrackingNumber { get; set; }

        public DateTime ShippedDate { get; set; }

        [MaxLength(20)]
        public string Status { get; set; } = "Preparing";
    }
}
