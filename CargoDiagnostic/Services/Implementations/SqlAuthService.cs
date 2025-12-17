using System.Data.SqlClient;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using CargoDiagnostic.Services.Interfaces;

namespace CargoDiagnostic.Services.Implementations
{
    public class SqlAuthService : BaseSqlService, IAuthService
    {
        public SqlAuthService(IConfiguration configuration) : base(configuration) { }

        public async Task<bool> AuthenticateWorkerAsync(string name, string phone)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();

            string query = "SELECT COUNT(1) FROM Worker WHERE FirstName = @Name AND Phone = @Phone";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Name", name);
            cmd.Parameters.AddWithValue("@Phone", phone);

            int count = (int)(await cmd.ExecuteScalarAsync() ?? 0);
            return count > 0;
        }
    }
}