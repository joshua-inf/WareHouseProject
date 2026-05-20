using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoPartsWarehouse.Models;
using AutoPartsWarehouse.Repositories;
using AutoPartsWarehouse.Services.Common;
using Microsoft.Extensions.Logging;

namespace AutoPartsWarehouse.Services
{
    public class NotificationService : INotificationService
    {
        private readonly IRepository<Notification> _notificationRepository;
        private readonly ILogger<NotificationService> _logger;

        public NotificationService(IRepository<Notification> notificationRepository, ILogger<NotificationService> logger)
        {
            _notificationRepository = notificationRepository ?? throw new ArgumentNullException(nameof(notificationRepository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<ServiceResult<IEnumerable<Notification>>> GetNotificationsForRoleAsync(string role)
        {
            try
            {
                var notifications = await _notificationRepository.FindAsync(n => n.RecipientRole == role || role == "Administrator");
                return ServiceResult<IEnumerable<Notification>>.Ok(notifications.OrderByDescending(n => n.CreatedAt));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting notifications for role {Role}", role);
                return ServiceResult<IEnumerable<Notification>>.Fail("Failed to load notifications.");
            }
        }

        public async Task<ServiceResult> MarkAllAsReadAsync(string role)
        {
            try
            {
                var notifications = await _notificationRepository.FindAsync(n => (n.RecipientRole == role || role == "Administrator") && !n.IsRead);
                foreach (var n in notifications)
                {
                    n.IsRead = true;
                    _notificationRepository.Update(n);
                }
                await _notificationRepository.SaveChangesAsync();
                _logger.LogInformation("Marked all notifications as read for role {Role}", role);
                return ServiceResult.Ok("All notifications marked as read.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking notifications as read for role {Role}", role);
                return ServiceResult.Fail("Failed to update notifications.");
            }
        }

        public async Task<ServiceResult> MarkAsReadAsync(int notificationId)
        {
            try
            {
                var notif = await _notificationRepository.GetByIdAsync(notificationId);
                if (notif == null)
                    return ServiceResult.Fail("Notification not found.");

                notif.IsRead = true;
                _notificationRepository.Update(notif);
                await _notificationRepository.SaveChangesAsync();

                _logger.LogInformation("Marked notification {NotificationId} as read.", notificationId);
                return ServiceResult.Ok("Notification marked as read.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error marking notification {NotificationId} as read.", notificationId);
                return ServiceResult.Fail("Failed to update notification.");
            }
        }

        public async Task<ServiceResult> CreateNotificationAsync(string recipientRole, string message)
        {
            try
            {
                var notification = new Notification
                {
                    RecipientRole = recipientRole,
                    Message = message,
                    IsRead = false,
                    CreatedAt = DateTime.Now
                };
                await _notificationRepository.AddAsync(notification);
                await _notificationRepository.SaveChangesAsync();
                _logger.LogInformation("Notification dispatched successfully to role {Role}", recipientRole);
                return ServiceResult.Ok("Notification dispatched successfully.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating notification for role {Role}", recipientRole);
                return ServiceResult.Fail("Failed to dispatch notification.");
            }
        }
    }
}
