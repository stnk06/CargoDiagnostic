using System.Collections.Generic;

namespace CargoDiagnostic.Models
{
    public class DashboardStats
    {
        public int TotalOrders { get; set; }
        public int ActiveOrders { get; set; }     
        public int CompletedOrders { get; set; }  
        public int OrdersThisMonth { get; set; }  

        public Dictionary<string, int> OrdersByStatus { get; set; } = new();
    }
}