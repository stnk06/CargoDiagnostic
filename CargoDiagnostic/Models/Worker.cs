using CommunityToolkit.Mvvm.ComponentModel;

namespace CargoDiagnostic.Models
{
    public class Worker : ObservableObject
    {
        public int Id { get; set; }

        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        public string Phone { get; set; } = string.Empty;

        public int PositionId { get; set; }
        public string PositionTitle { get; set; } = string.Empty;

        public string FullName => $"{LastName} {FirstName} ({PositionTitle})";

        public override string ToString() => FullName;
    }
}