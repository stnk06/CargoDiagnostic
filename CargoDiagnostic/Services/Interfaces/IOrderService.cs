using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CargoDiagnostic.Models;

namespace CargoDiagnostic.Services.Interfaces
{
    public interface IOrderService
    {
        Task<List<Order>> GetOrdersAsync(string searchText = "", int? statusId = null, int? workerId = null);
        Task<Order?> GetOrderByIdAsync(int id);
        Task CreateOrderAsync(Order order);
        Task UpdateOrderAsync(Order order);
        Task UpdateOrderStatusAsync(int orderId, int statusId);
        Task DeleteOrderAsync(int orderId);

        Task<DashboardStats> GetDashboardStatsAsync(DateTime? startDate = null, DateTime? endDate = null);
        Task<List<MasterPerformanceStats>> GetMasterPerformanceStatsAsync(DateTime? startDate = null, DateTime? endDate = null);
        Task<List<BrandStats>> GetBrandStatisticsAsync(DateTime? startDate = null, DateTime? endDate = null);
    }
}