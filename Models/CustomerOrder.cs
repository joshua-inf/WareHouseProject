using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace AutoPartsWarehouse.Models
{
    public class CustomerOrder
    {
        [Key]
        public int OrderID { get; set; }

        [Required]
        [MaxLength(50)]
        public string OrderNumber { get; set; } = string.Empty;

        [MaxLength(100)]
        public string? CustomerName { get; set; }

        public DateTime OrderDate { get; set; } = DateTime.Now;

        [MaxLength(30)]
        public string Status { get; set; } = "New"; // New, Fulfilled, Shipped

        [DataType(DataType.Currency)]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        // Navigation
        public ICollection<OrderItem>? OrderItems { get; set; }
        public Shipment? Shipment { get; set; }
    }
}
