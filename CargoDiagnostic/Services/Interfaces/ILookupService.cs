using System.Collections.Generic;
using System.Threading.Tasks;
using CargoDiagnostic.Models;

namespace CargoDiagnostic.Services.Interfaces
{
    public interface ILookupService
    {
        Task<List<TypeCar>> GetCarTypesAsync();
        Task<List<TypeTrailer>> GetTrailerTypesAsync();
        Task<List<Status>> GetStatusesAsync();
        Task<List<Position>> GetPositionsAsync();

        Task AddCarTypeAsync(string title);
        Task UpdateCarTypeAsync(TypeCar type);
        Task DeleteCarTypeAsync(int id);
        Task DeleteCarTypeCascadeAsync(int id);
        Task<bool> IsCarTypeInUseAsync(int typeId);
        Task AddTrailerTypeAsync(string title);
        Task UpdateTrailerTypeAsync(TypeTrailer type);
        Task DeleteTrailerTypeAsync(int id);
        Task DeleteTrailerTypeCascadeAsync(int id); 
        Task<bool> IsTrailerTypeInUseAsync(int typeId);
        Task<List<Car>> GetExistingCarsAsync();
        Task<List<Trailer>> GetExistingTrailersAsync();
        Task<List<Client>> GetClientsAsync();
        Task AddClientAsync(Client client);
        Task UpdateClientAsync(Client client);
        Task DeleteClientAsync(int id);
        Task AddCarAsync(Car car);
        Task UpdateCarAsync(Car car);
        Task AddTrailerAsync(Trailer trailer);
        Task UpdateTrailerAsync(Trailer trailer);
        Task DeleteCarAsync(int id);
        Task DeleteTrailerAsync(int id);
    }
}