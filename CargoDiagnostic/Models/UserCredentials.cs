namespace CargoDiagnostic.Models
{
    public class UserCredentials
    {
        public string WorkerName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public bool IsRemembered { get; set; }
    }
}