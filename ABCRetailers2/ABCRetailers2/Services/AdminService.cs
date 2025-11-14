using System.Data.SqlClient;
using ABCRetailers2.Models;

namespace ABCRetailers2.Services
{
    public class AdminService : IAdminService
    {
        private readonly string _connectionString;
        private readonly IAzureStorageService _storageService;

        public AdminService(IConfiguration configuration, IAzureStorageService storageService)
        {
            _connectionString = configuration.GetConnectionString("AzureSQL");
            _storageService = storageService;
        }

        public async Task<int> GetTotalUsersCountAsync()
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT COUNT(*) FROM AuthUsers WHERE IsActive = 1";
            using var command = new SqlCommand(query, connection);

            return (int)await command.ExecuteScalarAsync();
        }

        public async Task<int> GetTotalOrdersCountAsync()
        {
            var orders = await _storageService.GetEntitiesAsync<Order>("Orders");
            return orders.Count;
        }

        public async Task<int> GetPendingOrdersCountAsync()
        {
            var orders = await _storageService.GetEntitiesAsync<Order>("Orders");
            return orders.Count(o => o.Status == "Pending");
        }

        public async Task<decimal> GetTotalRevenueAsync()
        {
            var orders = await _storageService.GetEntitiesAsync<Order>("Orders");
            return orders.Where(o => o.Status == "Completed").Sum(o => o.TotalPrice);
        }

        public async Task<List<UserOrder>> GetRecentOrdersAsync(int count)
        {
            var allOrders = await _storageService.GetEntitiesAsync<Order>("Orders");
            var recentOrders = allOrders
                .OrderByDescending(o => o.OrderDate)
                .Take(count)
                .ToList();

            var userOrders = new List<UserOrder>();
            foreach (var order in recentOrders)
            {
                userOrders.Add(new UserOrder
                {
                    OrderId = order.OrderId,
                    OrderDate = order.OrderDate,
                    TotalAmount = order.TotalPrice,
                    Status = order.Status
                });
            }

            return userOrders;
        }

        public async Task<List<UserOrder>> GetAllOrdersWithUsersAsync()
        {
            // This would join Azure Table orders with SQL user data
            // For now, return basic orders
            var orders = await _storageService.GetEntitiesAsync<Order>("Orders");
            return orders.Select(o => new UserOrder
            {
                OrderId = o.OrderId,
                OrderDate = o.OrderDate,
                TotalAmount = o.TotalPrice,
                Status = o.Status,
                CustomerName = o.Username
            }).ToList();
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            var users = new List<User>();

            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT * FROM AuthUsers ORDER BY CreatedDate DESC";
            using var command = new SqlCommand(query, connection);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                users.Add(new User
                {
                    UserId = (Guid)reader["UserId"],
                    Username = reader["Username"].ToString(),
                    Email = reader["Email"].ToString(),
                    FirstName = reader["FirstName"].ToString(),
                    LastName = reader["LastName"].ToString(),
                    Role = reader["Role"].ToString(),
                    CreatedDate = (DateTime)reader["CreatedDate"],
                    IsActive = (bool)reader["IsActive"]
                });
            }

            return users;
        }
    }
}
