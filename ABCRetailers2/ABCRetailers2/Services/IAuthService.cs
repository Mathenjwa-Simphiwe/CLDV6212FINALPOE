using ABCRetailers2.Models;

namespace ABCRetailers2.Services
{
    public interface IAuthService
    {
        Task<User> AuthenticateAsync(string username, string password);
        Task<User> RegisterAsync(RegisterRequest request);
        Task<bool> UserExistsAsync(string username, string email);
        Task<User> GetUserByIdAsync(Guid userId);
    }
}
