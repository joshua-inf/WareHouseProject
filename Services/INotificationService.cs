using System.Collections.Generic;
using System.Threading.Tasks;
using AutoPartsWarehouse.Models;
using AutoPartsWarehouse.Services.Common;

namespace AutoPartsWarehouse.Services
{
    public interface INotificationService
    {
        Task<ServiceResult<IEnumerable<Notification>>> GetNotificationsForRoleAsync(string role);
        Task<ServiceResult> MarkAllAsReadAsync(string role);
        Task<ServiceResult> MarkAsReadAsync(int notificationId);
        Task<ServiceResult> CreateNotificationAsync(string recipientRole, string message);
    }
}
