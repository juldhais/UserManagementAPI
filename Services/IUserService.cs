using UserManagementAPI.Entities;
using UserManagementAPI.Models;

namespace UserManagementAPI.Services;

public interface IUserService
{
    Task<IEnumerable<User>> GetAllUsersAsync();
    Task<User?> GetUserByIdAsync(int id);
    Task<User> CreateUserAsync(CreateUserRequest createUserDto);
    Task<User?> UpdateUserAsync(int id, UpdateUserRequest updateUserDto);
    Task<bool> DeleteUserAsync(int id);
    Task<bool> UserExistsAsync(int id);
    Task<bool> EmailExistsAsync(string email, int? excludeUserId = null);
}
