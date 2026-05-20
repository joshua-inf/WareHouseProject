using System.Collections.Generic;
using System.Threading.Tasks;
using AutoPartsWarehouse.Models;
using AutoPartsWarehouse.Services.Common;

namespace AutoPartsWarehouse.Services
{
    public interface IWarehouseService
    {
        Task<ServiceResult<IEnumerable<PurchaseOrder>>> GetOpenPurchaseOrdersAsync();
        Task<ServiceResult> ReceivePOItemsAsync(int poNumber, Dictionary<int, int> receiveQuantities);
        Task<ServiceResult> CreateProductAndPurchaseOrderAsync(string sku, string name, string category, decimal unitPrice, int reorderLevel, int orderQuantity, string vendorName);
        Task<ServiceResult<IEnumerable<PendingStocking>>> GetPendingStockingAsync();
        Task<ServiceResult<IEnumerable<WarehouseLocation>>> GetWarehouseLocationsAsync();
        Task<ServiceResult> StockPendingItemAsync(int pendingStockingId, int locationId, int quantity);
        Task<ServiceResult<int>> GetTotalProductsCountAsync();
        Task<ServiceResult<int>> GetLowStockCountAsync();
        Task<ServiceResult<IEnumerable<LowStockItemDto>>> GetLowStockAlertsAsync();
        Task<ServiceResult<IEnumerable<Inventory>>> GetInventoryBySkuAsync(string sku);
    }

    public class LowStockItemDto
    {
        public string SKU { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int CurrentStock { get; set; }
        public int ReorderLevel { get; set; }
    }
}
