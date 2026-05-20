using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AutoPartsWarehouse.Models;
using AutoPartsWarehouse.Services.Common;

namespace AutoPartsWarehouse.Services
{
    public interface IOrderService
    {
        Task<ServiceResult<int>> GetPendingOrdersCountAsync();
        Task<ServiceResult<int>> GetShippedOrdersCountTodayAsync();
        Task<ServiceResult<IEnumerable<CustomerOrder>>> GetPendingOrdersAsync();
        Task<ServiceResult<IEnumerable<CustomerOrder>>> GetFulfilledOrdersAsync();
        Task<ServiceResult<Dictionary<int, int>>> PreCacheStockForOrdersAsync(IEnumerable<CustomerOrder> orders);
        Task<ServiceResult> FulfillOrderAsync(int orderId);
        Task<ServiceResult> ShipOrderAsync(int orderId, string carrier, string trackingNumber);
    }
}
