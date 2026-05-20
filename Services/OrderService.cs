using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoPartsWarehouse.Data;
using AutoPartsWarehouse.Models;
using AutoPartsWarehouse.Repositories;
using AutoPartsWarehouse.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AutoPartsWarehouse.Services
{
    public class OrderService : IOrderService
    {
        private readonly IRepository<CustomerOrder> _orderRepo;
        private readonly IRepository<Inventory> _inventoryRepo;
        private readonly IRepository<Shipment> _shipmentRepo;
        private readonly INotificationService _notificationService;
        private readonly HealthDbContext _context; // To support local Db transactions securely
        private readonly ILogger<OrderService> _logger;

        public OrderService(
            IRepository<CustomerOrder> orderRepo,
            IRepository<Inventory> inventoryRepo,
            IRepository<Shipment> shipmentRepo,
            INotificationService notificationService,
            HealthDbContext context,
            ILogger<OrderService> logger)
        {
            _orderRepo = orderRepo ?? throw new ArgumentNullException(nameof(orderRepo));
            _inventoryRepo = inventoryRepo ?? throw new ArgumentNullException(nameof(inventoryRepo));
            _shipmentRepo = shipmentRepo ?? throw new ArgumentNullException(nameof(shipmentRepo));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<ServiceResult<int>> GetPendingOrdersCountAsync()
        {
            try
            {
                int count = await _orderRepo.Query().CountAsync(o => o.Status == "New");
                return ServiceResult<int>.Ok(count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting pending orders count.");
                return ServiceResult<int>.Fail("Failed to count pending orders.");
            }
        }

        public async Task<ServiceResult<int>> GetShippedOrdersCountTodayAsync()
        {
            try
            {
                int count = await _shipmentRepo.Query().CountAsync(s => s.ShippedDate.Date == DateTime.Today);
                return ServiceResult<int>.Ok(count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting shipped orders count for today.");
                return ServiceResult<int>.Fail("Failed to count shipped orders.");
            }
        }

        public async Task<ServiceResult<IEnumerable<CustomerOrder>>> GetPendingOrdersAsync()
        {
            try
            {
                var list = await _orderRepo.Query()
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.Product)
                    .Where(o => o.Status == "New")
                    .OrderBy(o => o.OrderDate)
                    .ToListAsync();
                return ServiceResult<IEnumerable<CustomerOrder>>.Ok(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading pending orders.");
                return ServiceResult<IEnumerable<CustomerOrder>>.Fail("Failed to load pending customer orders.");
            }
        }

        public async Task<ServiceResult<IEnumerable<CustomerOrder>>> GetFulfilledOrdersAsync()
        {
            try
            {
                var list = await _orderRepo.Query()
                    .Include(o => o.OrderItems)
                    .Where(o => o.Status == "Fulfilled")
                    .OrderBy(o => o.OrderDate)
                    .ToListAsync();
                return ServiceResult<IEnumerable<CustomerOrder>>.Ok(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading fulfilled orders.");
                return ServiceResult<IEnumerable<CustomerOrder>>.Fail("Failed to load fulfilled customer orders.");
            }
        }

        public async Task<ServiceResult<Dictionary<int, int>>> PreCacheStockForOrdersAsync(IEnumerable<CustomerOrder> orders)
        {
            try
            {
                var cache = new Dictionary<int, int>();
                var allProductIds = orders.SelectMany(o => o.OrderItems?.Select(i => i.ProductID) ?? new List<int>()).Distinct();
                foreach (var pid in allProductIds)
                {
                    var totalStock = await _inventoryRepo.Query().Where(i => i.ProductID == pid).SumAsync(i => i.QuantityOnHand);
                    cache[pid] = totalStock;
                }
                return ServiceResult<Dictionary<int, int>>.Ok(cache);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error pre-caching stock for pending orders.");
                return ServiceResult<Dictionary<int, int>>.Fail("Failed to load stock cache.");
            }
        }

        public async Task<ServiceResult> FulfillOrderAsync(int orderId)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var order = await _orderRepo.Query()
                    .Include(o => o.OrderItems)
                        .ThenInclude(oi => oi.Product)
                    .FirstOrDefaultAsync(o => o.OrderID == orderId);

                if (order == null)
                    return ServiceResult.Fail($"Order ID {orderId} not found.");

                if (order.Status != "New")
                    return ServiceResult.Fail("Only 'New' orders can be fulfilled.");

                foreach (var item in order.OrderItems ?? new List<OrderItem>())
                {
                    int needed = item.Quantity;
                    var inventories = await _inventoryRepo.Query()
                        .Where(i => i.ProductID == item.ProductID && i.QuantityOnHand > 0)
                        .OrderBy(i => i.InventoryID)
                        .ToListAsync();

                    int totalAvailable = inventories.Sum(i => i.QuantityOnHand);
                    if (totalAvailable < needed)
                    {
                        return ServiceResult.Fail($"Insufficient stock for product '{item.Product?.Name}'. Required {item.Quantity}, available {totalAvailable}.");
                    }

                    foreach (var inv in inventories)
                    {
                        if (needed <= 0) break;
                        int deduct = Math.Min(needed, inv.QuantityOnHand);
                        inv.QuantityOnHand -= deduct;
                        needed -= deduct;
                        _inventoryRepo.Update(inv);
                    }
                }

                order.Status = "Fulfilled";
                _orderRepo.Update(order);

                await _orderRepo.SaveChangesAsync();
                await _inventoryRepo.SaveChangesAsync();
                await transaction.CommitAsync();

                // Dispatch notification
                await _notificationService.CreateNotificationAsync(
                    "Order Processing",
                    $"Order #{order.OrderNumber} has been fulfilled and is ready for shipping."
                );

                _logger.LogInformation("Successfully fulfilled order #{OrderNumber}.", order.OrderNumber);
                return ServiceResult.Ok($"Order {order.OrderNumber} fulfilled. Order Processing notified.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Fulfillment failed for Order ID {OrderId}", orderId);
                return ServiceResult.Fail($"Fulfillment failed: {ex.Message}");
            }
        }

        public async Task<ServiceResult> ShipOrderAsync(int orderId, string carrier, string trackingNumber)
        {
            if (string.IsNullOrWhiteSpace(carrier) || string.IsNullOrWhiteSpace(trackingNumber))
                return ServiceResult.Fail("Please enter both carrier and tracking number.");

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var order = await _orderRepo.GetByIdAsync(orderId);
                if (order == null)
                    return ServiceResult.Fail($"Order ID {orderId} not found.");

                if (order.Status != "Fulfilled")
                    return ServiceResult.Fail("Only 'Fulfilled' orders can be shipped.");

                order.Status = "Shipped";
                _orderRepo.Update(order);

                var shipment = new Shipment
                {
                    OrderID = order.OrderID,
                    Carrier = carrier,
                    TrackingNumber = trackingNumber,
                    ShippedDate = DateTime.Now,
                    Status = "Shipped"
                };
                await _shipmentRepo.AddAsync(shipment);

                await _orderRepo.SaveChangesAsync();
                await _shipmentRepo.SaveChangesAsync();
                await transaction.CommitAsync();

                // Dispatch notification
                await _notificationService.CreateNotificationAsync(
                    "Order Processing",
                    $"Order #{order.OrderNumber} has been shipped via {carrier}. Tracking: {trackingNumber}"
                );

                _logger.LogInformation("Successfully shipped Order #{OrderNumber} via {Carrier}.", order.OrderNumber, carrier);
                return ServiceResult.Ok($"Order {order.OrderNumber} shipped. Notification sent to Order Processing.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Shipping failed for Order ID {OrderId}.", orderId);
                return ServiceResult.Fail($"Shipping failed: {ex.Message}");
            }
        }
    }
}
