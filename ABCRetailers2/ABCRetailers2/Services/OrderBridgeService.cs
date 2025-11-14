using System.Data.SqlClient;
using ABCRetailers2.Models;

namespace ABCRetailers2.Services
{
    public class OrderBridgeService : IOrderBridgeService
    {
        private readonly string _sqlConnectionString;
        private readonly IAzureStorageService _storageService;

        public OrderBridgeService(IConfiguration configuration, IAzureStorageService storageService)
        {
            _sqlConnectionString = configuration.GetConnectionString("AzureSQL");
            _storageService = storageService;
        }

        public async Task<string> CreateIntegratedOrderAsync(Guid userId, List<CartItem> cartItems, string shippingAddress)
        {
            if (!cartItems.Any())
                throw new Exception("Cart is empty");

            var orderId = Guid.NewGuid().ToString();
            var totalAmount = cartItems.Sum(item => item.Quantity * item.UnitPrice);

            // 1. Create order in Azure Table Storage
            var tableOrder = new Order
            {
                OrderId = orderId,
                CustomerId = userId.ToString(),
                Username = "Customer", // This would come from user data
                ProductId = "multiple",
                ProductName = "Multiple Products",
                OrderDate = DateTime.UtcNow,
                Quantity = cartItems.Sum(item => item.Quantity),
                UnitPrice = totalAmount,
                TotalPrice = totalAmount,
                Status = "Pending"
            };

            await _storageService.UpsertEntityAsync("Orders", tableOrder);

            // 2. Create record in SQL UserOrders
            using var connection = new SqlConnection(_sqlConnectionString);
            await connection.OpenAsync();

            var query = @"INSERT INTO UserOrders (UserOrderId, UserId, OrderId, OrderDate, TotalAmount, ShippingAddress, Status) 
                         VALUES (@UserOrderId, @UserId, @OrderId, @OrderDate, @TotalAmount, @ShippingAddress, @Status)";

            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserOrderId", Guid.NewGuid());
            command.Parameters.AddWithValue("@UserId", userId);
            command.Parameters.AddWithValue("@OrderId", orderId);
            command.Parameters.AddWithValue("@OrderDate", DateTime.UtcNow);
            command.Parameters.AddWithValue("@TotalAmount", totalAmount);
            command.Parameters.AddWithValue("@ShippingAddress", shippingAddress);
            command.Parameters.AddWithValue("@Status", "Pending");

            await command.ExecuteNonQueryAsync();

            return orderId;
        }

        public async Task<List<UserOrder>> GetUserOrdersAsync(Guid userId)
        {
            var orders = new List<UserOrder>();

            using var connection = new SqlConnection(_sqlConnectionString);
            await connection.OpenAsync();

            var query = "SELECT * FROM UserOrders WHERE UserId = @UserId ORDER BY OrderDate DESC";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", userId);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                orders.Add(new UserOrder
                {
                    UserOrderId = (Guid)reader["UserOrderId"],
                    UserId = (Guid)reader["UserId"],
                    OrderId = reader["OrderId"].ToString(),
                    OrderDate = (DateTime)reader["OrderDate"],
                    TotalAmount = (decimal)reader["TotalAmount"],
                    Status = reader["Status"].ToString(),
                    ShippingAddress = reader["ShippingAddress"].ToString()
                });
            }
            return orders;
        }

        public async Task UpdateOrderStatusAsync(Guid userOrderId, string status)
        {
            using var connection = new SqlConnection(_sqlConnectionString);
            await connection.OpenAsync();

            // Get OrderId first
            var getQuery = "SELECT OrderId FROM UserOrders WHERE UserOrderId = @UserOrderId";
            using var getCommand = new SqlCommand(getQuery, connection);
            getCommand.Parameters.AddWithValue("@UserOrderId", userOrderId);

            var orderId = (string)await getCommand.ExecuteScalarAsync();

            if (string.IsNullOrEmpty(orderId))
                throw new Exception("Order not found");

            // Update SQL
            var updateSqlQuery = "UPDATE UserOrders SET Status = @Status WHERE UserOrderId = @UserOrderId";
            using var updateSqlCommand = new SqlCommand(updateSqlQuery, connection);
            updateSqlCommand.Parameters.AddWithValue("@Status", status);
            updateSqlCommand.Parameters.AddWithValue("@UserOrderId", userOrderId);
            await updateSqlCommand.ExecuteNonQueryAsync();

            // Update Azure Table
            var existingOrder = await _storageService.GetEntityAsync<Order>("Orders", "Order", orderId);
            if (existingOrder != null)
            {
                existingOrder.Status = status;
                await _storageService.UpsertEntityAsync("Orders", existingOrder);
            }
        }

        public async Task<List<UserOrder>> GetAllOrdersAsync()
        {
            var orders = new List<UserOrder>();

            using var connection = new SqlConnection(_sqlConnectionString);
            await connection.OpenAsync();

            var query = @"SELECT uo.*, au.Username, au.FirstName, au.LastName, au.Email
                         FROM UserOrders uo 
                         INNER JOIN AuthUsers au ON uo.UserId = au.UserId 
                         ORDER BY uo.OrderDate DESC";

            using var command = new SqlCommand(query, connection);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                orders.Add(new UserOrder
                {
                    UserOrderId = (Guid)reader["UserOrderId"],
                    UserId = (Guid)reader["UserId"],
                    OrderId = reader["OrderId"].ToString(),
                    OrderDate = (DateTime)reader["OrderDate"],
                    TotalAmount = (decimal)reader["TotalAmount"],
                    Status = reader["Status"].ToString(),
                    ShippingAddress = reader["ShippingAddress"].ToString(),
                    CustomerName = $"{reader["FirstName"]} {reader["LastName"]}"
                });
            }

            return orders;
        }

        public async Task<UserOrder> GetOrderByIdAsync(Guid userOrderId)
        {
            using var connection = new SqlConnection(_sqlConnectionString);
            await connection.OpenAsync();

            var query = @"SELECT uo.*, au.Username, au.FirstName, au.LastName, au.Email
                         FROM UserOrders uo 
                         INNER JOIN AuthUsers au ON uo.UserId = au.UserId 
                         WHERE uo.UserOrderId = @UserOrderId";

            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserOrderId", userOrderId);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new UserOrder
                {
                    UserOrderId = (Guid)reader["UserOrderId"],
                    UserId = (Guid)reader["UserId"],
                    OrderId = reader["OrderId"].ToString(),
                    OrderDate = (DateTime)reader["OrderDate"],
                    TotalAmount = (decimal)reader["TotalAmount"],
                    Status = reader["Status"].ToString(),
                    ShippingAddress = reader["ShippingAddress"].ToString(),
                    CustomerName = $"{reader["FirstName"]} {reader["LastName"]}"
                };
            }

            return null;
        }

        public async Task<List<UserOrder>> GetOrdersByStatusAsync(string status)
        {
            var orders = new List<UserOrder>();

            using var connection = new SqlConnection(_sqlConnectionString);
            await connection.OpenAsync();

            var query = @"SELECT uo.*, au.Username, au.FirstName, au.LastName
                         FROM UserOrders uo 
                         INNER JOIN AuthUsers au ON uo.UserId = au.UserId 
                         WHERE uo.Status = @Status
                         ORDER BY uo.OrderDate DESC";

            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Status", status);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                orders.Add(new UserOrder
                {
                    UserOrderId = (Guid)reader["UserOrderId"],
                    UserId = (Guid)reader["UserId"],
                    OrderId = reader["OrderId"].ToString(),
                    OrderDate = (DateTime)reader["OrderDate"],
                    TotalAmount = (decimal)reader["TotalAmount"],
                    Status = reader["Status"].ToString(),
                    ShippingAddress = reader["ShippingAddress"].ToString(),
                    CustomerName = $"{reader["FirstName"]} {reader["LastName"]}"
                });
            }

            return orders;
        }

        public async Task<bool> CancelOrderAsync(Guid userOrderId, string reason = "")
        {
            using var connection = new SqlConnection(_sqlConnectionString);
            await connection.OpenAsync();

            // Get order details first
            var getQuery = "SELECT OrderId FROM UserOrders WHERE UserOrderId = @UserOrderId";
            using var getCommand = new SqlCommand(getQuery, connection);
            getCommand.Parameters.AddWithValue("@UserOrderId", userOrderId);

            var orderId = (string)await getCommand.ExecuteScalarAsync();

            if (string.IsNullOrEmpty(orderId))
                return false;

            // Update status to Cancelled in SQL
            var updateSqlQuery = "UPDATE UserOrders SET Status = 'Cancelled' WHERE UserOrderId = @UserOrderId";
            using var updateSqlCommand = new SqlCommand(updateSqlQuery, connection);
            updateSqlCommand.Parameters.AddWithValue("@UserOrderId", userOrderId);
            await updateSqlCommand.ExecuteNonQueryAsync();

            // Update Azure Table
            var existingOrder = await _storageService.GetEntityAsync<Order>("Orders", "Order", orderId);
            if (existingOrder != null)
            {
                existingOrder.Status = "Cancelled";
                await _storageService.UpsertEntityAsync("Orders", existingOrder);
            }

            return true;
        }

        public async Task<List<UserOrder>> GetOrdersByDateRangeAsync(DateTime startDate, DateTime endDate)
        {
            var orders = new List<UserOrder>();

            using var connection = new SqlConnection(_sqlConnectionString);
            await connection.OpenAsync();

            var query = @"SELECT uo.*, au.Username, au.FirstName, au.LastName
                         FROM UserOrders uo 
                         INNER JOIN AuthUsers au ON uo.UserId = au.UserId 
                         WHERE uo.OrderDate >= @StartDate AND uo.OrderDate <= @EndDate
                         ORDER BY uo.OrderDate DESC";

            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@StartDate", startDate);
            command.Parameters.AddWithValue("@EndDate", endDate);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                orders.Add(new UserOrder
                {
                    UserOrderId = (Guid)reader["UserOrderId"],
                    UserId = (Guid)reader["UserId"],
                    OrderId = reader["OrderId"].ToString(),
                    OrderDate = (DateTime)reader["OrderDate"],
                    TotalAmount = (decimal)reader["TotalAmount"],
                    Status = reader["Status"].ToString(),
                    ShippingAddress = reader["ShippingAddress"].ToString(),
                    CustomerName = $"{reader["FirstName"]} {reader["LastName"]}"
                });
            }

            return orders;
        }
    }
}