using System;
using System.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace CargoDiagnostic.Services.Implementations
{
    public abstract class BaseSqlService
    {
        private readonly string _connectionString;

        protected BaseSqlService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                                ?? throw new InvalidOperationException("Строка подключения не найдена.");
        }

        protected SqlConnection GetConnection() => new SqlConnection(_connectionString);
    }
}