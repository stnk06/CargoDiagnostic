using System;

namespace CargoDiagnostic.Models
{
    public class MasterPerformanceStats
    {
        public string MasterName { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public int TotalOrders { get; set; }
        public int CompletedOrders { get; set; }

        public double Efficiency => TotalOrders == 0 ? 0 : (double)CompletedOrders / TotalOrders * 100;

        public DateTime? LastOrderDate { get; set; }
    }
}