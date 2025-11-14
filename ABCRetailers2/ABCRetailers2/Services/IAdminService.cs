using ABCRetailers2.Models;

namespace ABCRetailers2.Services
{
    public interface IAdminService
    {
        Task<int> GetTotalUsersCountAsync();
        Task<int> GetTotalOrdersCountAsync();
        Task<int> GetPendingOrdersCountAsync();
        Task<decimal> GetTotalRevenueAsync();
        Task<List<UserOrder>> GetRecentOrdersAsync(int count);
        Task<List<UserOrder>> GetAllOrdersWithUsersAsync();
        Task<List<User>> GetAllUsersAsync();
    }
}
