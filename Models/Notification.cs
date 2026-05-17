using System;
using System.ComponentModel.DataAnnotations;

namespace AutoPartsWarehouse.Models
{
    public class Notification
    {
        [Key]
        public int NotificationID { get; set; }

        [MaxLength(50)]
        public string? RecipientRole { get; set; } // e.g., "Accounts Payable", "Fulfillment Officer"

        [MaxLength(500)]
        public string? Message { get; set; }

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
