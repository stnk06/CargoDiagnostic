using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using CargoDiagnostic.Models;
using CargoDiagnostic.Services.Interfaces;

namespace CargoDiagnostic.Services.Implementations
{
    public class SqlWorkerService : BaseSqlService, IWorkerService
    {
        public SqlWorkerService(IConfiguration configuration) : base(configuration) { }

        public async Task<List<Worker>> GetWorkersAsync()
        {
            var list = new List<Worker>();
            using var conn = GetConnection();
            await conn.OpenAsync();

            string query = @"SELECT w.ID, w.FirstName, w.LastName, w.ID_Position, p.Title, w.Phone
                             FROM Worker w 
                             JOIN Position p ON w.ID_Position = p.ID
                             ORDER BY w.LastName";

            using var cmd = new SqlCommand(query, conn);
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new Worker
                {
                    Id = reader.GetInt32(0),
                    FirstName = reader.GetString(1),
                    LastName = reader.GetString(2),
                    PositionId = reader.GetInt32(3),
                    PositionTitle = reader.GetString(4),
                    Phone = reader.IsDBNull(5) ? "" : reader.GetString(5) 
                });
            }
            return list;
        }

        public async Task AddWorkerAsync(Worker worker)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            string query = "INSERT INTO Worker (FirstName, LastName, ID_Position, Phone) VALUES (@First, @Last, @PosId, @Phone)";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@First", worker.FirstName);
            cmd.Parameters.AddWithValue("@Last", worker.LastName);
            cmd.Parameters.AddWithValue("@PosId", worker.PositionId);
            cmd.Parameters.AddWithValue("@Phone", worker.Phone ?? "");
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task UpdateWorkerAsync(Worker worker)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();

            string query = @"UPDATE Worker 
                             SET FirstName = @First, 
                                 LastName = @Last, 
                                 ID_Position = @PosId,
                                 Phone = @Phone
                             WHERE ID = @Id";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Id", worker.Id);
            cmd.Parameters.AddWithValue("@First", worker.FirstName);
            cmd.Parameters.AddWithValue("@Last", worker.LastName);
            cmd.Parameters.AddWithValue("@PosId", worker.PositionId);
            cmd.Parameters.AddWithValue("@Phone", worker.Phone ?? "");

            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeleteWorkerAsync(int id)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var cmd = new SqlCommand("DELETE FROM Worker WHERE ID = @Id", conn);
            cmd.Parameters.AddWithValue("@Id", id);
            await cmd.ExecuteNonQueryAsync();
        }
    }
}