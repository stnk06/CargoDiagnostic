using CargoDiagnostic.Models;

namespace CargoDiagnostic.Services.Interfaces
{
    public interface ISettingsService
    {
        void SaveCredentials(UserCredentials credentials);
        UserCredentials? LoadCredentials();
        void ClearCredentials();
    }
}