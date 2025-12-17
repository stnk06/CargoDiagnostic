using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using CargoDiagnostic.Models;
using CargoDiagnostic.Services.Interfaces;

namespace CargoDiagnostic.Services.Implementations
{
    public class SqlLookupService : BaseSqlService, ILookupService
    {
        public SqlLookupService(IConfiguration configuration) : base(configuration) { }

        private async Task<List<T>> GetLookupItemsAsync<T>(string tableName) where T : LookupItem, new()
        {
            var list = new List<T>();
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var cmd = new SqlCommand($"SELECT ID, Title FROM {tableName} ORDER BY Title", conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new T { Id = reader.GetInt32(0), Title = reader.GetString(1) });
            }
            return list;
        }

        public Task<List<TypeCar>> GetCarTypesAsync() => GetLookupItemsAsync<TypeCar>("TypeCar");
        public Task<List<TypeTrailer>> GetTrailerTypesAsync() => GetLookupItemsAsync<TypeTrailer>("TypeTrailer");
        public Task<List<Status>> GetStatusesAsync() => GetLookupItemsAsync<Status>("Status");
        public Task<List<Position>> GetPositionsAsync() => GetLookupItemsAsync<Position>("Position");

        private async Task AddLookupItemAsync(string tableName, string title)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var cmd = new SqlCommand($"INSERT INTO {tableName} (Title) VALUES (@Title)", conn);
            cmd.Parameters.AddWithValue("@Title", title);
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task UpdateLookupItemAsync(string tableName, int id, string title)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var cmd = new SqlCommand($"UPDATE {tableName} SET Title = @Title WHERE ID = @Id", conn);
            cmd.Parameters.AddWithValue("@Title", title);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();
        }

        private async Task DeleteItemAsync(string tableName, int id)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var cmd = new SqlCommand($"DELETE FROM {tableName} WHERE ID = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            int rowsAffected = await cmd.ExecuteNonQueryAsync();
            if (rowsAffected == 0) throw new Exception("Запись не найдена или уже удалена.");
        }

        public Task AddCarTypeAsync(string title) => AddLookupItemAsync("TypeCar", title);
        public Task UpdateCarTypeAsync(TypeCar type) => UpdateLookupItemAsync("TypeCar", type.Id, type.Title);
        public Task DeleteCarTypeAsync(int id) => DeleteItemAsync("TypeCar", id);

        public async Task DeleteCarTypeCascadeAsync(int id)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var transaction = conn.BeginTransaction();

            try
            {
                using (var cmd = new SqlCommand("DELETE FROM Car WHERE ID_TypeCar = @Id", conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    await cmd.ExecuteNonQueryAsync();
                }

                using (var cmd = new SqlCommand("DELETE FROM TypeCar WHERE ID = @Id", conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    await cmd.ExecuteNonQueryAsync();
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task<bool> IsCarTypeInUseAsync(int typeId)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var cmd = new SqlCommand("SELECT COUNT(*) FROM Car WHERE ID_TypeCar = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", typeId);
            return (int)await cmd.ExecuteScalarAsync() > 0;
        }

        public Task AddTrailerTypeAsync(string title) => AddLookupItemAsync("TypeTrailer", title);
        public Task UpdateTrailerTypeAsync(TypeTrailer type) => UpdateLookupItemAsync("TypeTrailer", type.Id, type.Title);
        public Task DeleteTrailerTypeAsync(int id) => DeleteItemAsync("TypeTrailer", id);

        public async Task DeleteTrailerTypeCascadeAsync(int id)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var transaction = conn.BeginTransaction();

            try
            {
                using (var cmd = new SqlCommand("DELETE FROM Trailer WHERE ID_TypeTrailer = @Id", conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    await cmd.ExecuteNonQueryAsync();
                }

                using (var cmd = new SqlCommand("DELETE FROM TypeTrailer WHERE ID = @Id", conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    await cmd.ExecuteNonQueryAsync();
                }

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task<bool> IsTrailerTypeInUseAsync(int typeId)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var cmd = new SqlCommand("SELECT COUNT(*) FROM Trailer WHERE ID_TypeTrailer = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", typeId);
            return (int)await cmd.ExecuteScalarAsync() > 0;
        }

        public async Task<List<Car>> GetExistingCarsAsync()
        {
            var list = new List<Car>();
            using var conn = GetConnection();
            await conn.OpenAsync();
            string query = @"
                SELECT c.ID, c.Brand, c.Model, c.Year, c.VIN, c.NumPlate, c.ID_TypeCar, t.Title
                FROM Car c
                JOIN TypeCar t ON c.ID_TypeCar = t.ID
                ORDER BY c.Brand, c.Model";

            using var cmd = new SqlCommand(query, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new Car
                {
                    Id = reader.GetInt32(0),
                    Brand = reader.GetString(1),
                    Model = reader.GetString(2),
                    Year = reader.GetInt32(3),
                    Vin = reader.GetString(4),
                    NumPlate = reader.GetString(5),
                    TypeCarId = reader.GetInt32(6),
                    TypeCarTitle = reader.GetString(7)
                });
            }
            return list;
        }

        public async Task<List<Trailer>> GetExistingTrailersAsync()
        {
            var list = new List<Trailer>();
            using var conn = GetConnection();
            await conn.OpenAsync();
            string query = @"
                SELECT t.ID, t.Brand, t.Model, t.VIN, t.NumPlate, t.ID_TypeTrailer, tt.Title
                FROM Trailer t
                JOIN TypeTrailer tt ON t.ID_TypeTrailer = tt.ID
                ORDER BY t.Brand, t.Model";

            using var cmd = new SqlCommand(query, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new Trailer
                {
                    Id = reader.GetInt32(0),
                    Brand = reader.GetString(1),
                    Model = reader.GetString(2),
                    Vin = reader.GetString(3),
                    NumPlate = reader.GetString(4),
                    TypeTrailerId = reader.GetInt32(5),
                    TypeTrailerTitle = reader.GetString(6) 
                });
            }
            return list;
        }

        public async Task<List<Client>> GetClientsAsync()
        {
            var list = new List<Client>();
            using var conn = GetConnection();
            await conn.OpenAsync();
            string query = "SELECT ID, FirstName, LastName, Phone FROM Client ORDER BY LastName, FirstName";
            using var cmd = new SqlCommand(query, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new Client
                {
                    Id = reader.GetInt32(0),
                    FirstName = reader.GetString(1),
                    LastName = reader.GetString(2),
                    Phone = reader.GetString(3)
                });
            }
            return list;
        }

        public async Task AddClientAsync(Client client)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            string query = "INSERT INTO Client (FirstName, LastName, Phone) VALUES (@F, @L, @P)";
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@F", client.FirstName);
            cmd.Parameters.AddWithValue("@L", client.LastName);
            cmd.Parameters.AddWithValue("@P", client.Phone);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateClientAsync(Client client)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            string query = "UPDATE Client SET FirstName=@F, LastName=@L, Phone=@P WHERE ID=@Id";
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Id", client.Id);
            cmd.Parameters.AddWithValue("@F", client.FirstName);
            cmd.Parameters.AddWithValue("@L", client.LastName);
            cmd.Parameters.AddWithValue("@P", client.Phone);
            await cmd.ExecuteNonQueryAsync();
        }

        public Task DeleteClientAsync(int id) => DeleteItemAsync("Client", id);

        public async Task AddCarAsync(Car car)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            string query = "INSERT INTO Car (Brand, Model, Year, VIN, NumPlate, ID_TypeCar) VALUES (@Brand, @Model, @Year, @Vin, @Num, @TypeId)";
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Brand", car.Brand);
            cmd.Parameters.AddWithValue("@Model", car.Model);
            cmd.Parameters.AddWithValue("@Year", car.Year);
            cmd.Parameters.AddWithValue("@Vin", car.Vin);
            cmd.Parameters.AddWithValue("@Num", car.NumPlate);
            cmd.Parameters.AddWithValue("@TypeId", car.TypeCarId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateCarAsync(Car car)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            string query = "UPDATE Car SET Brand=@Brand, Model=@Model, Year=@Year, VIN=@Vin, NumPlate=@Num, ID_TypeCar=@TypeId WHERE ID=@Id";
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Id", car.Id);
            cmd.Parameters.AddWithValue("@Brand", car.Brand);
            cmd.Parameters.AddWithValue("@Model", car.Model);
            cmd.Parameters.AddWithValue("@Year", car.Year);
            cmd.Parameters.AddWithValue("@Vin", car.Vin);
            cmd.Parameters.AddWithValue("@Num", car.NumPlate);
            cmd.Parameters.AddWithValue("@TypeId", car.TypeCarId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task AddTrailerAsync(Trailer trailer)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            string query = "INSERT INTO Trailer (Brand, Model, VIN, NumPlate, ID_TypeTrailer) VALUES (@Brand, @Model, @Vin, @Num, @TypeId)";
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Brand", trailer.Brand);
            cmd.Parameters.AddWithValue("@Model", trailer.Model);
            cmd.Parameters.AddWithValue("@Vin", trailer.Vin);
            cmd.Parameters.AddWithValue("@Num", trailer.NumPlate);
            cmd.Parameters.AddWithValue("@TypeId", trailer.TypeTrailerId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateTrailerAsync(Trailer trailer)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            string query = "UPDATE Trailer SET Brand=@Brand, Model=@Model, VIN=@Vin, NumPlate=@Num, ID_TypeTrailer=@TypeId WHERE ID=@Id";
            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Id", trailer.Id);
            cmd.Parameters.AddWithValue("@Brand", trailer.Brand);
            cmd.Parameters.AddWithValue("@Model", trailer.Model);
            cmd.Parameters.AddWithValue("@Vin", trailer.Vin);
            cmd.Parameters.AddWithValue("@Num", trailer.NumPlate);
            cmd.Parameters.AddWithValue("@TypeId", trailer.TypeTrailerId);
            await cmd.ExecuteNonQueryAsync();
        }

        public Task DeleteCarAsync(int id) => DeleteItemAsync("Car", id);
        public Task DeleteTrailerAsync(int id) => DeleteItemAsync("Trailer", id);
    }
}