using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CargoDiagnostic.Models;

namespace CargoDiagnostic.Services.Interfaces
{
    public interface IReportService
    {
        Task GenerateOrdersReportAsync(IEnumerable<Order> orders, string filePath);
        Task GenerateMasterReportAsync(IEnumerable<MasterPerformanceStats> stats, string filePath, DateTime start, DateTime end);

        Task GenerateBrandReportAsync(IEnumerable<BrandStats> stats, string filePath, DateTime start, DateTime end);
    }
}