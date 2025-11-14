using ABCRetailAPP.Models;

namespace ABCRetailAPP.Services
{
    public interface IAuthService
    {
        Task<User> AuthenticateAsync(string username, string password);
        Task<User> RegisterAsync(User user, string password);
        Task<User> GetUserByIdAsync(int userId);
        Task<User> GetUserByUsernameAsync(string username);
        Task<bool> UpdateLastLoginAsync(int userId);
    }
}
