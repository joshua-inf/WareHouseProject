using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AutoPartsWarehouse.Models;
using AutoPartsWarehouse.Repositories;
using AutoPartsWarehouse.Services.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace AutoPartsWarehouse.Services
{
    public class WarehouseService : IWarehouseService
    {
        private readonly IRepository<Product> _productRepo;
        private readonly IRepository<PurchaseOrder> _poRepo;
        private readonly IRepository<POItem> _poItemRepo;
        private readonly IRepository<PendingStocking> _pendingStockingRepo;
        private readonly IRepository<WarehouseLocation> _locationRepo;
        private readonly IRepository<Inventory> _inventoryRepo;
        private readonly INotificationService _notificationService;
        private readonly ILogger<WarehouseService> _logger;

        public WarehouseService(
            IRepository<Product> productRepo,
            IRepository<PurchaseOrder> poRepo,
            IRepository<POItem> poItemRepo,
            IRepository<PendingStocking> pendingStockingRepo,
            IRepository<WarehouseLocation> locationRepo,
            IRepository<Inventory> inventoryRepo,
            INotificationService notificationService,
            ILogger<WarehouseService> logger)
        {
            _productRepo = productRepo ?? throw new ArgumentNullException(nameof(productRepo));
            _poRepo = poRepo ?? throw new ArgumentNullException(nameof(poRepo));
            _poItemRepo = poItemRepo ?? throw new ArgumentNullException(nameof(poItemRepo));
            _pendingStockingRepo = pendingStockingRepo ?? throw new ArgumentNullException(nameof(pendingStockingRepo));
            _locationRepo = locationRepo ?? throw new ArgumentNullException(nameof(locationRepo));
            _inventoryRepo = inventoryRepo ?? throw new ArgumentNullException(nameof(inventoryRepo));
            _notificationService = notificationService ?? throw new ArgumentNullException(nameof(notificationService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<ServiceResult<IEnumerable<PurchaseOrder>>> GetOpenPurchaseOrdersAsync()
        {
            try
            {
                var openPOs = await _poRepo.Query()
                    .Include(po => po.POItems)
                        .ThenInclude(pi => pi.Product)
                    .Where(po => po.Status != "Closed")
                    .ToListAsync();

                return ServiceResult<IEnumerable<PurchaseOrder>>.Ok(openPOs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching open Purchase Orders.");
                return ServiceResult<IEnumerable<PurchaseOrder>>.Fail("Failed to load purchase orders.");
            }
        }

        public async Task<ServiceResult> ReceivePOItemsAsync(int poNumber, Dictionary<int, int> receiveQuantities)
        {
            try
            {
                var po = await _poRepo.Query()
                    .Include(p => p.POItems)
                    .FirstOrDefaultAsync(p => p.PONumber == poNumber);

                if (po == null)
                    return ServiceResult.Fail($"Purchase Order #{poNumber} not found.");

                bool anyReceived = false;

                foreach (var item in po.POItems)
                {
                    int qty = receiveQuantities.GetValueOrDefault(item.POItemID, 0);
                    if (qty > 0)
                    {
                        item.QuantityReceived += qty;

                        var pending = new PendingStocking
                        {
                            SourceType = "Vendor",
                            ProductID = item.ProductID,
                            Quantity = qty,
                            LocationID = null
                        };
                        await _pendingStockingRepo.AddAsync(pending);
                        anyReceived = true;
                    }
                }

                if (!anyReceived)
                    return ServiceResult.Fail("No quantities were received.");

                bool allFullyReceived = po.POItems.All(i => i.QuantityReceived >= i.QuantityOrdered);
                if (allFullyReceived)
                    po.Status = "Closed";

                await _poRepo.SaveChangesAsync();
                await _pendingStockingRepo.SaveChangesAsync();

                // Notify Accounts Payable
                await _notificationService.CreateNotificationAsync(
                    "Accounts Payable",
                    $"PO #{po.PONumber} from {po.VendorName} has been partially/fully received. Please process payment."
                );

                _logger.LogInformation("Successfully received items for PO #{PONumber}. Status: {Status}", poNumber, po.Status);
                return ServiceResult.Ok($"Successfully received items for PO #{poNumber}. Accounts Payable notified.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing receiving for PO #{PONumber}.", poNumber);
                return ServiceResult.Fail($"Failed to receive items: {ex.Message}");
            }
        }

        public async Task<ServiceResult> CreateProductAndPurchaseOrderAsync(
            string sku, string name, string category, decimal unitPrice, int reorderLevel, int orderQuantity, string vendorName)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(sku) || string.IsNullOrWhiteSpace(name))
                    return ServiceResult.Fail("SKU and Product Name are required.");

                // 1. Create the new product
                var product = new Product
                {
                    SKU = sku,
                    Name = name,
                    Category = category,
                    UnitPrice = unitPrice,
                    ReorderLevel = reorderLevel > 0 ? reorderLevel : 10
                };
                await _productRepo.AddAsync(product);
                await _productRepo.SaveChangesAsync();

                // 2. Create new Purchase Order
                int newPONumber = await _poRepo.Query().MaxAsync(po => (int?)po.PONumber) ?? 1000;
                newPONumber++;

                var purchaseOrder = new PurchaseOrder
                {
                    PONumber = newPONumber,
                    VendorName = string.IsNullOrWhiteSpace(vendorName) ? "New Vendor" : vendorName,
                    OrderDate = DateTime.Now,
                    Status = "Pending"
                };
                await _poRepo.AddAsync(purchaseOrder);
                await _poRepo.SaveChangesAsync();

                // 3. Add PO item
                int orderQty = orderQuantity > 0 ? orderQuantity : 1;
                var poItem = new POItem
                {
                    PONumber = purchaseOrder.PONumber,
                    ProductID = product.ProductID,
                    QuantityOrdered = orderQty,
                    QuantityReceived = 0
                };
                await _poItemRepo.AddAsync(poItem);
                await _poItemRepo.SaveChangesAsync();

                _logger.LogInformation("Successfully created product '{ProductName}' (SKU: {SKU}) and PO #{PONumber}.", name, sku, newPONumber);
                return ServiceResult.Ok($"Product '{name}' created with PO #{newPONumber}.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating product and Purchase Order.");
                return ServiceResult.Fail($"Failed to create product and purchase order: {ex.Message}");
            }
        }

        public async Task<ServiceResult<IEnumerable<PendingStocking>>> GetPendingStockingAsync()
        {
            try
            {
                var list = await _pendingStockingRepo.Query()
                    .Include(ps => ps.Product)
                    .ToListAsync();
                return ServiceResult<IEnumerable<PendingStocking>>.Ok(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching pending stocking list.");
                return ServiceResult<IEnumerable<PendingStocking>>.Fail("Failed to load pending stocking.");
            }
        }

        public async Task<ServiceResult<IEnumerable<WarehouseLocation>>> GetWarehouseLocationsAsync()
        {
            try
            {
                var list = await _locationRepo.GetAllAsync();
                return ServiceResult<IEnumerable<WarehouseLocation>>.Ok(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching warehouse locations.");
                return ServiceResult<IEnumerable<WarehouseLocation>>.Fail("Failed to load locations.");
            }
        }

        public async Task<ServiceResult> StockPendingItemAsync(int pendingStockingId, int locationId, int quantity)
        {
            try
            {
                var pending = await _pendingStockingRepo.GetByIdAsync(pendingStockingId);
                if (pending == null)
                    return ServiceResult.Fail("Pending item not found.");

                var location = await _locationRepo.GetByIdAsync(locationId);
                if (location == null)
                    return ServiceResult.Fail("Location not found.");

                if (quantity <= 0 || quantity > pending.Quantity)
                    return ServiceResult.Fail($"Invalid quantity. Must be between 1 and {pending.Quantity}.");

                // Check if product is already in inventory at this location
                var inventory = (await _inventoryRepo.FindAsync(i => i.ProductID == pending.ProductID && i.LocationID == locationId)).FirstOrDefault();

                if (inventory == null)
                {
                    inventory = new Inventory
                    {
                        ProductID = pending.ProductID,
                        LocationID = locationId,
                        QuantityOnHand = quantity,
                        LastUpdated = DateTime.Now
                    };
                    await _inventoryRepo.AddAsync(inventory);
                }
                else
                {
                    inventory.QuantityOnHand += quantity;
                    inventory.LastUpdated = DateTime.Now;
                    _inventoryRepo.Update(inventory);
                }

                if (quantity >= pending.Quantity)
                {
                    _pendingStockingRepo.Delete(pending);
                }
                else
                {
                    pending.Quantity -= quantity;
                    _pendingStockingRepo.Update(pending);
                }

                await _inventoryRepo.SaveChangesAsync();
                await _pendingStockingRepo.SaveChangesAsync();

                _logger.LogInformation("Stocked {Qty} of Product ID {PID} into Location ID {LocID}", quantity, pending.ProductID, locationId);
                return ServiceResult.Ok("Item successfully stocked in warehouse location.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error stocking pending item {PendingID} in location {LocationID}", pendingStockingId, locationId);
                return ServiceResult.Fail($"Failed to stock item: {ex.Message}");
            }
        }

        public async Task<ServiceResult<int>> GetTotalProductsCountAsync()
        {
            try
            {
                int count = await _productRepo.Query().CountAsync();
                return ServiceResult<int>.Ok(count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error counting total products.");
                return ServiceResult<int>.Fail("Failed to get product count.");
            }
        }

        public async Task<ServiceResult<int>> GetLowStockCountAsync()
        {
            try
            {
                var alerts = await GetLowStockAlertsAsync();
                if (alerts.Success && alerts.Data != null)
                {
                    return ServiceResult<int>.Ok(alerts.Data.Count());
                }
                return ServiceResult<int>.Ok(0);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting low stock count.");
                return ServiceResult<int>.Fail("Failed to count low stock products.");
            }
        }

        public async Task<ServiceResult<IEnumerable<LowStockItemDto>>> GetLowStockAlertsAsync()
        {
            try
            {
                var lowStockQuery = from p in _productRepo.Query()
                                    join i in _inventoryRepo.Query() on p.ProductID equals i.ProductID
                                    where i.QuantityOnHand <= p.ReorderLevel
                                    select new LowStockItemDto
                                    {
                                        SKU = p.SKU,
                                        Name = p.Name,
                                        CurrentStock = i.QuantityOnHand,
                                        ReorderLevel = p.ReorderLevel
                                    };

                var list = await lowStockQuery.ToListAsync();
                return ServiceResult<IEnumerable<LowStockItemDto>>.Ok(list);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching low stock alerts.");
                return ServiceResult<IEnumerable<LowStockItemDto>>.Fail("Failed to load low stock alerts.");
            }
        }

        public async Task<ServiceResult<IEnumerable<Inventory>>> GetInventoryBySkuAsync(string sku)
        {
            try
            {
                var product = await _productRepo.Query().FirstOrDefaultAsync(p => p.SKU == sku);
                if (product == null)
                    return ServiceResult<IEnumerable<Inventory>>.Fail($"Product with SKU '{sku}' not found.");

                var inventory = await _inventoryRepo.Query()
                    .Include(i => i.WarehouseLocation)
                    .Where(i => i.ProductID == product.ProductID && i.QuantityOnHand > 0)
                    .ToListAsync();

                return ServiceResult<IEnumerable<Inventory>>.Ok(inventory, product.Name); // Pass product name in the message
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching inventory locations for SKU {Sku}", sku);
                return ServiceResult<IEnumerable<Inventory>>.Fail("Failed to query product inventory location.");
            }
        }
    }
}
