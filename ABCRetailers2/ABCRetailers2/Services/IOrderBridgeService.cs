using ABCRetailers2.Models;

namespace ABCRetailers2.Services
{
    public interface IOrderBridgeService
    {
        /// <summary>
        /// Creates an integrated order that bridges the Azure Table Storage system with the SQL authentication system
        /// </summary>
        Task<string> CreateIntegratedOrderAsync(Guid userId, List<CartItem> cartItems, string shippingAddress);

        /// <summary>
        /// Gets all orders for a specific user
        /// </summary>
        Task<List<UserOrder>> GetUserOrdersAsync(Guid userId);

        /// <summary>
        /// Updates the status of an order in both systems (SQL and Azure Table Storage)
        /// </summary>
        Task UpdateOrderStatusAsync(Guid userOrderId, string status);

        /// <summary>
        /// Gets all orders with user information (for admin purposes)
        /// </summary>
        Task<List<UserOrder>> GetAllOrdersAsync();

        /// <summary>
        /// Gets a specific order by its ID
        /// </summary>
        Task<UserOrder> GetOrderByIdAsync(Guid userOrderId);

        /// <summary>
        /// Gets orders by status
        /// </summary>
        Task<List<UserOrder>> GetOrdersByStatusAsync(string status);

        /// <summary>
        /// Cancels an order and updates stock if necessary
        /// </summary>
        Task<bool> CancelOrderAsync(Guid userOrderId, string reason = "");

        /// <summary>
        /// Gets orders within a date range
        /// </summary>
        Task<List<UserOrder>> GetOrdersByDateRangeAsync(DateTime startDate, DateTime endDate);
    }
}