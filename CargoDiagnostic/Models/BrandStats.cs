using System.Collections.Generic;

namespace CargoDiagnostic.Models
{
    public class BrandStats
    {
        public string BrandName { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;

        public string ModelName { get; set; } = string.Empty;

        public int Count { get; set; }
        public double Percentage { get; set; }

        public List<BrandModelStat> Models { get; set; } = new();
    }

    public class BrandModelStat
    {
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}