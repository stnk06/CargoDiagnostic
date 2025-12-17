using System.Collections.Generic;
using System.Threading.Tasks;
using CargoDiagnostic.Models;

namespace CargoDiagnostic.Services.Interfaces
{
    public interface IWorkerService
    {
        Task<List<Worker>> GetWorkersAsync();
        Task AddWorkerAsync(Worker worker);

        Task UpdateWorkerAsync(Worker worker);

        Task DeleteWorkerAsync(int id);
    }
}