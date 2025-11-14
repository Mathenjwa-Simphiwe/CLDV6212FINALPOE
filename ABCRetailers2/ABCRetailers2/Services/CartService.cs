using System.Data.SqlClient;
using ABCRetailers2.Models;

namespace ABCRetailers2.Services
{
    public class CartService : ICartService
    {
        private readonly string _connectionString;

        public CartService(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("AzureSQL");
        }

        public async Task<List<CartItem>> GetCartAsync(Guid userId)
        {
            var cartItems = new List<CartItem>();

            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT * FROM ShoppingCart WHERE UserId = @UserId ORDER BY AddedDate DESC";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", userId);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                cartItems.Add(new CartItem
                {
                    CartId = (Guid)reader["CartId"],
                    UserId = (Guid)reader["UserId"],
                    ProductId = reader["ProductId"].ToString(),
                    ProductName = reader["ProductName"].ToString(),
                    Quantity = (int)reader["Quantity"],
                    UnitPrice = (decimal)reader["UnitPrice"],
                    AddedDate = (DateTime)reader["AddedDate"]
                });
            }
            return cartItems;
        }

        public async Task<CartItem> GetCartItemAsync(Guid cartId)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT * FROM ShoppingCart WHERE CartId = @CartId";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@CartId", cartId);

            using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                return new CartItem
                {
                    CartId = (Guid)reader["CartId"],
                    UserId = (Guid)reader["UserId"],
                    ProductId = reader["ProductId"].ToString(),
                    ProductName = reader["ProductName"].ToString(),
                    Quantity = (int)reader["Quantity"],
                    UnitPrice = (decimal)reader["UnitPrice"],
                    AddedDate = (DateTime)reader["AddedDate"]
                };
            }
            return null;
        }

        public async Task AddToCartAsync(Guid userId, CartItem item)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            // Check if item exists
            var checkQuery = "SELECT CartId, Quantity FROM ShoppingCart WHERE UserId = @UserId AND ProductId = @ProductId";
            using var checkCommand = new SqlCommand(checkQuery, connection);
            checkCommand.Parameters.AddWithValue("@UserId", userId);
            checkCommand.Parameters.AddWithValue("@ProductId", item.ProductId);

            var existingCartId = Guid.Empty;
            var existingQty = 0;

            using (var reader = await checkCommand.ExecuteReaderAsync())
            {
                if (await reader.ReadAsync())
                {
                    existingCartId = (Guid)reader["CartId"];
                    existingQty = (int)reader["Quantity"];
                }
            }

            if (existingCartId != Guid.Empty)
            {
                // Update existing
                var updateQuery = "UPDATE ShoppingCart SET Quantity = @Quantity WHERE CartId = @CartId";
                using var updateCommand = new SqlCommand(updateQuery, connection);
                updateCommand.Parameters.AddWithValue("@Quantity", existingQty + item.Quantity);
                updateCommand.Parameters.AddWithValue("@CartId", existingCartId);
                await updateCommand.ExecuteNonQueryAsync();
            }
            else
            {
                // Add new item
                var insertQuery = @"INSERT INTO ShoppingCart (CartId, UserId, ProductId, ProductName, Quantity, UnitPrice, AddedDate) 
                                  VALUES (@CartId, @UserId, @ProductId, @ProductName, @Quantity, @UnitPrice, @AddedDate)";
                using var insertCommand = new SqlCommand(insertQuery, connection);
                insertCommand.Parameters.AddWithValue("@CartId", Guid.NewGuid());
                insertCommand.Parameters.AddWithValue("@UserId", userId);
                insertCommand.Parameters.AddWithValue("@ProductId", item.ProductId);
                insertCommand.Parameters.AddWithValue("@ProductName", item.ProductName);
                insertCommand.Parameters.AddWithValue("@Quantity", item.Quantity);
                insertCommand.Parameters.AddWithValue("@UnitPrice", item.UnitPrice);
                insertCommand.Parameters.AddWithValue("@AddedDate", DateTime.UtcNow);
                await insertCommand.ExecuteNonQueryAsync();
            }
        }

        public async Task RemoveFromCartAsync(Guid cartId)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "DELETE FROM ShoppingCart WHERE CartId = @CartId";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@CartId", cartId);
            await command.ExecuteNonQueryAsync();
        }

        public async Task UpdateCartQuantityAsync(Guid cartId, int quantity)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            if (quantity <= 0)
            {
                await RemoveFromCartAsync(cartId);
                return;
            }

            var query = "UPDATE ShoppingCart SET Quantity = @Quantity WHERE CartId = @CartId";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@Quantity", quantity);
            command.Parameters.AddWithValue("@CartId", cartId);
            await command.ExecuteNonQueryAsync();
        }

        public async Task ClearCartAsync(Guid userId)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "DELETE FROM ShoppingCart WHERE UserId = @UserId";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", userId);
            await command.ExecuteNonQueryAsync();
        }

        public async Task<int> GetCartItemCountAsync(Guid userId)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT COUNT(*) FROM ShoppingCart WHERE UserId = @UserId";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", userId);

            var result = await command.ExecuteScalarAsync();
            return result != null ? Convert.ToInt32(result) : 0;
        }

        public async Task<decimal> GetCartTotalAsync(Guid userId)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT SUM(Quantity * UnitPrice) FROM ShoppingCart WHERE UserId = @UserId";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", userId);

            var result = await command.ExecuteScalarAsync();
            return result != DBNull.Value ? Convert.ToDecimal(result) : 0;
        }

        public async Task<bool> ProductExistsInCartAsync(Guid userId, string productId)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            var query = "SELECT COUNT(*) FROM ShoppingCart WHERE UserId = @UserId AND ProductId = @ProductId";
            using var command = new SqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", userId);
            command.Parameters.AddWithValue("@ProductId", productId);

            var count = (int)await command.ExecuteScalarAsync();
            return count > 0;
        }

        public async Task MergeCartAsync(Guid userId, List<CartItem> temporaryCartItems)
        {
            if (!temporaryCartItems.Any()) return;

            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();

            foreach (var tempItem in temporaryCartItems)
            {
                // Check if product already exists in user's cart
                var checkQuery = "SELECT CartId, Quantity FROM ShoppingCart WHERE UserId = @UserId AND ProductId = @ProductId";
                using var checkCommand = new SqlCommand(checkQuery, connection);
                checkCommand.Parameters.AddWithValue("@UserId", userId);
                checkCommand.Parameters.AddWithValue("@ProductId", tempItem.ProductId);

                var existingCartId = Guid.Empty;
                var existingQty = 0;

                using (var reader = await checkCommand.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync())
                    {
                        existingCartId = (Guid)reader["CartId"];
                        existingQty = (int)reader["Quantity"];
                    }
                }

                if (existingCartId != Guid.Empty)
                {
                    // Update existing item
                    var updateQuery = "UPDATE ShoppingCart SET Quantity = @Quantity WHERE CartId = @CartId";
                    using var updateCommand = new SqlCommand(updateQuery, connection);
                    updateCommand.Parameters.AddWithValue("@Quantity", existingQty + tempItem.Quantity);
                    updateCommand.Parameters.AddWithValue("@CartId", existingCartId);
                    await updateCommand.ExecuteNonQueryAsync();
                }
                else
                {
                    // Add new item
                    var insertQuery = @"INSERT INTO ShoppingCart (CartId, UserId, ProductId, ProductName, Quantity, UnitPrice, AddedDate) 
                                      VALUES (@CartId, @UserId, @ProductId, @ProductName, @Quantity, @UnitPrice, @AddedDate)";
                    using var insertCommand = new SqlCommand(insertQuery, connection);
                    insertCommand.Parameters.AddWithValue("@CartId", Guid.NewGuid());
                    insertCommand.Parameters.AddWithValue("@UserId", userId);
                    insertCommand.Parameters.AddWithValue("@ProductId", tempItem.ProductId);
                    insertCommand.Parameters.AddWithValue("@ProductName", tempItem.ProductName);
                    insertCommand.Parameters.AddWithValue("@Quantity", tempItem.Quantity);
                    insertCommand.Parameters.AddWithValue("@UnitPrice", tempItem.UnitPrice);
                    insertCommand.Parameters.AddWithValue("@AddedDate", DateTime.UtcNow);
                    await insertCommand.ExecuteNonQueryAsync();
                }
            }
        }

        public async Task<CartSummary> GetCartSummaryAsync(Guid userId)
        {
            var cartItems = await GetCartAsync(userId);
            var itemCount = await GetCartItemCountAsync(userId);
            var totalPrice = await GetCartTotalAsync(userId);

            return new CartSummary
            {
                ItemCount = itemCount,
                TotalPrice = totalPrice,
                Items = cartItems
            };
        }
    }
}