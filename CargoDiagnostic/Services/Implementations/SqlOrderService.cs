using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using CargoDiagnostic.Models;
using CargoDiagnostic.Services.Interfaces;

namespace CargoDiagnostic.Services.Implementations
{
    public class SqlOrderService : BaseSqlService, IOrderService
    {
        public SqlOrderService(IConfiguration configuration) : base(configuration) { }

        public async Task<List<Order>> GetOrdersAsync(string searchText = "", int? statusId = null, int? workerId = null)
        {
            var list = new List<Order>();
            using var conn = GetConnection();
            await conn.OpenAsync();

            string query = @"
                SELECT 
                    o.ID, o.DateOfCreation, o.Comment, o.ID_Status, s.Title as StatusTitle,
                    c.Brand, c.Model, c.Year, c.NumPlate, c.VIN,
                    t.Brand, t.Model, t.NumPlate, t.VIN,
                    cl.FirstName, cl.LastName, cl.Phone,
                    w.FirstName, w.LastName, p.Title
                FROM Orders o
                JOIN Coupling cp ON o.ID_Coupling = cp.ID
                JOIN Car c ON cp.ID_Car = c.ID
                JOIN Trailer t ON cp.ID_Trailer = t.ID
                JOIN Client cl ON o.ID_Client = cl.ID
                JOIN Status s ON o.ID_Status = s.ID
                JOIN Worker w ON o.ID_Worker = w.ID
                JOIN Position p ON w.ID_Position = p.ID
                WHERE 1=1";

            if (!string.IsNullOrEmpty(searchText))
            {
                query += @" AND (c.Brand LIKE @Search OR c.NumPlate LIKE @Search 
                           OR t.Brand LIKE @Search OR cl.LastName LIKE @Search 
                           OR w.LastName LIKE @Search)";
            }

            if (statusId.HasValue) query += " AND o.ID_Status = @StatusId";
            if (workerId.HasValue) query += " AND o.ID_Worker = @WorkerId";

            query += " ORDER BY o.DateOfCreation DESC";

            using var cmd = new SqlCommand(query, conn);
            if (!string.IsNullOrEmpty(searchText)) cmd.Parameters.AddWithValue("@Search", $"%{searchText}%");
            if (statusId.HasValue) cmd.Parameters.AddWithValue("@StatusId", statusId.Value);
            if (workerId.HasValue) cmd.Parameters.AddWithValue("@WorkerId", workerId.Value);

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var order = new Order
                {
                    Id = reader.GetInt32(0),
                    DateOfCreation = reader.GetDateTime(1),
                    Comment = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    StatusId = reader.GetInt32(3),
                    StatusTitle = reader.GetString(4)
                };

                order.Car.Brand = reader.GetString(5);
                order.Car.Model = reader.GetString(6);
                order.Car.Year = reader.GetInt32(7);
                order.Car.NumPlate = reader.GetString(8);
                order.Car.Vin = reader.GetString(9);

                order.Trailer.Brand = reader.GetString(10);
                order.Trailer.Model = reader.GetString(11);
                order.Trailer.NumPlate = reader.GetString(12);
                order.Trailer.Vin = reader.GetString(13);

                order.Client.FirstName = reader.GetString(14);
                order.Client.LastName = reader.GetString(15);
                order.Client.Phone = reader.GetString(16);

                order.Worker = new Worker
                {
                    FirstName = reader.GetString(17),
                    LastName = reader.GetString(18),
                    PositionTitle = reader.GetString(19)
                };

                list.Add(order);
            }
            return list;
        }

        public async Task<Order?> GetOrderByIdAsync(int id)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();

            string query = @"
                SELECT 
                    o.ID, o.DateOfCreation, o.Comment, o.ID_Status, o.ID_Worker,
                    c.ID, c.Brand, c.Model, c.Year, c.VIN, c.NumPlate, c.ID_TypeCar,
                    t.ID, t.Brand, t.Model, t.VIN, t.NumPlate, t.ID_TypeTrailer,
                    cl.ID, cl.FirstName, cl.LastName, cl.Phone
                FROM Orders o
                JOIN Coupling cp ON o.ID_Coupling = cp.ID
                JOIN Car c ON cp.ID_Car = c.ID
                JOIN Trailer t ON cp.ID_Trailer = t.ID
                JOIN Client cl ON o.ID_Client = cl.ID
                WHERE o.ID = @Id";

            using var cmd = new SqlCommand(query, conn);
            cmd.Parameters.AddWithValue("@Id", id);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var order = new Order
                {
                    Id = reader.GetInt32(0),
                    DateOfCreation = reader.GetDateTime(1),
                    Comment = reader.IsDBNull(2) ? "" : reader.GetString(2),
                    StatusId = reader.GetInt32(3),
                    WorkerId = reader.GetInt32(4)
                };

                order.Car = new Car
                {
                    Id = reader.GetInt32(5),
                    Brand = reader.GetString(6),
                    Model = reader.GetString(7),
                    Year = reader.GetInt32(8),
                    Vin = reader.GetString(9),
                    NumPlate = reader.GetString(10),
                    TypeCarId = reader.GetInt32(11)
                };

                order.Trailer = new Trailer
                {
                    Id = reader.GetInt32(12),
                    Brand = reader.GetString(13),
                    Model = reader.GetString(14),
                    Vin = reader.GetString(15),
                    NumPlate = reader.GetString(16),
                    TypeTrailerId = reader.GetInt32(17)
                };

                order.Client = new Client
                {
                    Id = reader.GetInt32(18),
                    FirstName = reader.GetString(19),
                    LastName = reader.GetString(20),
                    Phone = reader.GetString(21)
                };

                return order;
            }
            return null;
        }

        public async Task CreateOrderAsync(Order order)
        {
            if (order.Car.TypeCarId <= 0) throw new ArgumentException("Не выбран тип кузова автомобиля");
            if (order.Trailer.TypeTrailerId <= 0) throw new ArgumentException("Не выбран тип прицепа");

            using var conn = GetConnection();
            await conn.OpenAsync();
            using var transaction = conn.BeginTransaction();

            try
            {
                string sqlCar = @"INSERT INTO Car (Brand, Model, Year, VIN, NumPlate, ID_TypeCar) 
                                  VALUES (@Brand, @Model, @Year, @Vin, @Num, @TypeId);
                                  SELECT CAST(SCOPE_IDENTITY() as int);";
                int carId;
                using (var cmd = new SqlCommand(sqlCar, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@Brand", order.Car.Brand ?? "");
                    cmd.Parameters.AddWithValue("@Model", order.Car.Model ?? "");
                    cmd.Parameters.AddWithValue("@Year", order.Car.Year);
                    cmd.Parameters.AddWithValue("@Vin", order.Car.Vin ?? "");
                    cmd.Parameters.AddWithValue("@Num", order.Car.NumPlate ?? "");
                    cmd.Parameters.AddWithValue("@TypeId", order.Car.TypeCarId);
                    carId = (int)(await cmd.ExecuteScalarAsync() ?? 0);
                }

                string sqlTrailer = @"INSERT INTO Trailer (Brand, Model, VIN, NumPlate, ID_TypeTrailer) 
                                      VALUES (@Brand, @Model, @Vin, @Num, @TypeId);
                                      SELECT CAST(SCOPE_IDENTITY() as int);";
                int trailerId;
                using (var cmd = new SqlCommand(sqlTrailer, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@Brand", order.Trailer.Brand ?? "");
                    cmd.Parameters.AddWithValue("@Model", order.Trailer.Model ?? "");
                    cmd.Parameters.AddWithValue("@Vin", order.Trailer.Vin ?? "");
                    cmd.Parameters.AddWithValue("@Num", order.Trailer.NumPlate ?? "");
                    cmd.Parameters.AddWithValue("@TypeId", order.Trailer.TypeTrailerId);
                    trailerId = (int)(await cmd.ExecuteScalarAsync() ?? 0);
                }

                int clientId = order.Client.Id;
                if (clientId == 0)
                {
                    string sqlClient = @"INSERT INTO Client (LastName, FirstName, Phone) 
                                         VALUES (@Last, @First, @Phone);
                                         SELECT CAST(SCOPE_IDENTITY() as int);";
                    using (var cmd = new SqlCommand(sqlClient, conn, transaction))
                    {
                        cmd.Parameters.AddWithValue("@Last", order.Client.LastName ?? "");
                        cmd.Parameters.AddWithValue("@First", order.Client.FirstName ?? "");
                        cmd.Parameters.AddWithValue("@Phone", order.Client.Phone ?? "");
                        clientId = (int)(await cmd.ExecuteScalarAsync() ?? 0);
                    }
                }
                else
                {
                    string sqlClientUpdate = @"UPDATE Client SET LastName=@Last, FirstName=@First, Phone=@Phone WHERE ID=@Id";
                    using (var cmd = new SqlCommand(sqlClientUpdate, conn, transaction))
                    {
                        cmd.Parameters.AddWithValue("@Id", clientId);
                        cmd.Parameters.AddWithValue("@Last", order.Client.LastName ?? "");
                        cmd.Parameters.AddWithValue("@First", order.Client.FirstName ?? "");
                        cmd.Parameters.AddWithValue("@Phone", order.Client.Phone ?? "");
                        await cmd.ExecuteNonQueryAsync();
                    }
                }

                string sqlCoupling = @"INSERT INTO Coupling (ID_Car, ID_Trailer) 
                                       VALUES (@CarId, @TrailerId);
                                       SELECT CAST(SCOPE_IDENTITY() as int);";
                int couplingId;
                using (var cmd = new SqlCommand(sqlCoupling, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@CarId", carId);
                    cmd.Parameters.AddWithValue("@TrailerId", trailerId);
                    couplingId = (int)(await cmd.ExecuteScalarAsync() ?? 0);
                }

                string sqlOrder = @"INSERT INTO Orders (ID_Coupling, ID_Worker, ID_Client, DateOfCreation, Comment, ID_Status) 
                                    VALUES (@CouplingId, @WorkerId, @ClientId, @Date, @Comment, @Status)";
                using (var cmd = new SqlCommand(sqlOrder, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@CouplingId", couplingId);
                    cmd.Parameters.AddWithValue("@WorkerId", order.WorkerId);
                    cmd.Parameters.AddWithValue("@ClientId", clientId);
                    cmd.Parameters.AddWithValue("@Date", order.DateOfCreation);
                    cmd.Parameters.AddWithValue("@Comment", order.Comment ?? "");
                    cmd.Parameters.AddWithValue("@Status", 1);
                    await cmd.ExecuteNonQueryAsync();
                }

                transaction.Commit();
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                throw new Exception($"Ошибка при создании заявки в БД: {ex.Message}", ex);
            }
        }

        public async Task UpdateOrderAsync(Order order)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var transaction = conn.BeginTransaction();

            try
            {
                string sqlCar = @"UPDATE Car SET Brand=@B, Model=@M, Year=@Y, VIN=@V, NumPlate=@N, ID_TypeCar=@T WHERE ID=@ID";
                using (var cmd = new SqlCommand(sqlCar, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@ID", order.Car.Id);
                    cmd.Parameters.AddWithValue("@B", order.Car.Brand);
                    cmd.Parameters.AddWithValue("@M", order.Car.Model);
                    cmd.Parameters.AddWithValue("@Y", order.Car.Year);
                    cmd.Parameters.AddWithValue("@V", order.Car.Vin);
                    cmd.Parameters.AddWithValue("@N", order.Car.NumPlate);
                    cmd.Parameters.AddWithValue("@T", order.Car.TypeCarId);
                    await cmd.ExecuteNonQueryAsync();
                }

                string sqlTrailer = @"UPDATE Trailer SET Brand=@B, Model=@M, VIN=@V, NumPlate=@N, ID_TypeTrailer=@T WHERE ID=@ID";
                using (var cmd = new SqlCommand(sqlTrailer, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@ID", order.Trailer.Id);
                    cmd.Parameters.AddWithValue("@B", order.Trailer.Brand);
                    cmd.Parameters.AddWithValue("@M", order.Trailer.Model);
                    cmd.Parameters.AddWithValue("@V", order.Trailer.Vin);
                    cmd.Parameters.AddWithValue("@N", order.Trailer.NumPlate);
                    cmd.Parameters.AddWithValue("@T", order.Trailer.TypeTrailerId);
                    await cmd.ExecuteNonQueryAsync();
                }

                string sqlClient = @"UPDATE Client SET LastName=@L, FirstName=@F, Phone=@P WHERE ID=@ID";
                using (var cmd = new SqlCommand(sqlClient, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@ID", order.Client.Id);
                    cmd.Parameters.AddWithValue("@L", order.Client.LastName);
                    cmd.Parameters.AddWithValue("@F", order.Client.FirstName);
                    cmd.Parameters.AddWithValue("@P", order.Client.Phone);
                    await cmd.ExecuteNonQueryAsync();
                }

                string sqlOrder = @"UPDATE Orders SET Comment=@C, ID_Status=@S WHERE ID=@ID";
                using (var cmd = new SqlCommand(sqlOrder, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@ID", order.Id);
                    cmd.Parameters.AddWithValue("@C", order.Comment);
                    cmd.Parameters.AddWithValue("@S", order.StatusId);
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

        public async Task UpdateOrderStatusAsync(int orderId, int statusId)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var cmd = new SqlCommand("UPDATE Orders SET ID_Status = @StatusId WHERE ID = @Id", conn);
            cmd.Parameters.AddWithValue("@StatusId", statusId);
            cmd.Parameters.AddWithValue("@Id", orderId);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task DeleteOrderAsync(int orderId)
        {
            using var conn = GetConnection();
            await conn.OpenAsync();
            using var transaction = conn.BeginTransaction();

            try
            {
                int couplingId = 0, carId = 0, trailerId = 0;

                string q1 = "SELECT ID_Coupling FROM Orders WHERE ID = @Id";
                using (var cmd = new SqlCommand(q1, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@Id", orderId);
                    var res = await cmd.ExecuteScalarAsync();
                    if (res != null) couplingId = (int)res;
                    else return;
                }

                string q2 = "SELECT ID_Car, ID_Trailer FROM Coupling WHERE ID = @Id";
                using (var cmd = new SqlCommand(q2, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@Id", couplingId);
                    using var reader = await cmd.ExecuteReaderAsync();
                    if (await reader.ReadAsync())
                    {
                        carId = reader.GetInt32(0);
                        trailerId = reader.GetInt32(1);
                    }
                }

                using (var cmd = new SqlCommand("DELETE FROM Orders WHERE ID = @Id", conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@Id", orderId);
                    await cmd.ExecuteNonQueryAsync();
                }

                using (var cmd = new SqlCommand("DELETE FROM Coupling WHERE ID = @Id", conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@Id", couplingId);
                    await cmd.ExecuteNonQueryAsync();
                }

                if (carId > 0) await new SqlCommand($"DELETE FROM Car WHERE ID = {carId}", conn, transaction).ExecuteNonQueryAsync();
                if (trailerId > 0) await new SqlCommand($"DELETE FROM Trailer WHERE ID = {trailerId}", conn, transaction).ExecuteNonQueryAsync();

                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task<DashboardStats> GetDashboardStatsAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var stats = new DashboardStats();
            using var conn = GetConnection();
            await conn.OpenAsync();

            string dateFilter = "";
            if (startDate.HasValue && endDate.HasValue)
            {
                dateFilter = " AND (DateOfCreation >= @Start AND DateOfCreation <= @End)";
            }

            var cmdTotal = new SqlCommand($"SELECT COUNT(*) FROM Orders WHERE 1=1 {dateFilter}", conn);
            var cmdActive = new SqlCommand($"SELECT COUNT(*) FROM Orders WHERE ID_Status NOT IN (3, 4) {dateFilter}", conn);
            var cmdCompleted = new SqlCommand($"SELECT COUNT(*) FROM Orders WHERE ID_Status = 3 {dateFilter}", conn);
            var cmdMonth = new SqlCommand($"SELECT COUNT(*) FROM Orders WHERE MONTH(DateOfCreation) = MONTH(GETDATE()) AND YEAR(DateOfCreation) = YEAR(GETDATE()) {dateFilter}", conn);
            var cmdChart = new SqlCommand($"SELECT s.Title, COUNT(o.ID) FROM Orders o JOIN Status s ON o.ID_Status = s.ID WHERE 1=1 {dateFilter} GROUP BY s.Title", conn);

            if (startDate.HasValue && endDate.HasValue)
            {
                AddDateParams(cmdTotal, startDate, endDate);
                AddDateParams(cmdActive, startDate, endDate);
                AddDateParams(cmdCompleted, startDate, endDate);
                AddDateParams(cmdMonth, startDate, endDate);
                AddDateParams(cmdChart, startDate, endDate);
            }

            stats.TotalOrders = (int)await cmdTotal.ExecuteScalarAsync();
            stats.ActiveOrders = (int)await cmdActive.ExecuteScalarAsync();
            stats.CompletedOrders = (int)await cmdCompleted.ExecuteScalarAsync();
            stats.OrdersThisMonth = (int)await cmdMonth.ExecuteScalarAsync();

            using (var reader = await cmdChart.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    stats.OrdersByStatus.Add(reader.GetString(0), reader.GetInt32(1));
                }
            }

            return stats;
        }

        public async Task<List<MasterPerformanceStats>> GetMasterPerformanceStatsAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var list = new List<MasterPerformanceStats>();
            using var conn = GetConnection();
            await conn.OpenAsync();

            string dateFilter = "";
            if (startDate.HasValue && endDate.HasValue)
            {
                dateFilter = " AND (o.DateOfCreation >= @Start AND o.DateOfCreation <= @End)";
            }

            string query = $@"
                SELECT 
                    w.LastName + ' ' + w.FirstName as MasterName,
                    p.Title as Position,
                    COUNT(o.ID) as TotalOrders,
                    (SELECT COUNT(*) FROM Orders o2 WHERE o2.ID_Worker = w.ID AND o2.ID_Status = 3 {dateFilter.Replace("o.", "o2.")}) as CompletedOrders,
                    MAX(o.DateOfCreation) as LastOrderDate
                FROM Worker w
                JOIN Position p ON w.ID_Position = p.ID
                LEFT JOIN Orders o ON w.ID = o.ID_Worker {dateFilter}
                GROUP BY w.ID, w.LastName, w.FirstName, p.Title
                ORDER BY TotalOrders DESC";

            using var cmd = new SqlCommand(query, conn);
            if (startDate.HasValue && endDate.HasValue)
            {
                AddDateParams(cmd, startDate, endDate);
            }

            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                list.Add(new MasterPerformanceStats
                {
                    MasterName = reader.GetString(0),
                    Position = reader.GetString(1),
                    TotalOrders = reader.GetInt32(2),
                    CompletedOrders = reader.GetInt32(3),
                    LastOrderDate = reader.IsDBNull(4) ? null : (DateTime?)reader.GetDateTime(4)
                });
            }
            return list;
        }

        public async Task<List<BrandStats>> GetBrandStatisticsAsync(DateTime? startDate = null, DateTime? endDate = null)
        {
            var list = new List<BrandStats>();
            using var conn = GetConnection();
            await conn.OpenAsync();

            string dateFilter = "";
            if (startDate.HasValue && endDate.HasValue)
            {
                dateFilter = " AND (o.DateOfCreation >= @Start AND o.DateOfCreation <= @End)";
            }

            string query = $@"
                SELECT Brand, Model, Category, COUNT(*) as TotalCount
                FROM (
                    SELECT c.Brand, c.Model, 'Автомобиль' as Category
                    FROM Orders o
                    JOIN Coupling cp ON o.ID_Coupling = cp.ID
                    JOIN Car c ON cp.ID_Car = c.ID
                    WHERE 1=1 {dateFilter}
                    
                    UNION ALL
                    
                    SELECT t.Brand, t.Model, 'Прицеп' as Category
                    FROM Orders o
                    JOIN Coupling cp ON o.ID_Coupling = cp.ID
                    JOIN Trailer t ON cp.ID_Trailer = t.ID
                    WHERE 1=1 {dateFilter}
                ) as Combined
                GROUP BY Brand, Model, Category
                ORDER BY TotalCount DESC";

            using var cmd = new SqlCommand(query, conn);
            if (startDate.HasValue && endDate.HasValue)
            {
                AddDateParams(cmd, startDate, endDate);
            }

            using (var reader = await cmd.ExecuteReaderAsync())
            {
                while (await reader.ReadAsync())
                {
                    var item = new BrandStats
                    {
                        BrandName = reader.GetString(0),
                        ModelName = reader.GetString(1),
                        Category = reader.GetString(2),
                        Count = reader.GetInt32(3)
                    };
                    list.Add(item);
                }
            }

            return list;
        }

        private void AddDateParams(SqlCommand cmd, DateTime? start, DateTime? end)
        {
            cmd.Parameters.AddWithValue("@Start", start ?? DateTime.MinValue);
            cmd.Parameters.AddWithValue("@End", end ?? DateTime.MaxValue);
        }
    }
}