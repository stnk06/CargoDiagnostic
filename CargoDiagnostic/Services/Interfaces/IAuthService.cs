using System.Threading.Tasks;

namespace CargoDiagnostic.Services.Interfaces
{
    public interface IAuthService
    {
        Task<bool> AuthenticateWorkerAsync(string name, string phone);
    }
}