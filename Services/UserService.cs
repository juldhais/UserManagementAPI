using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using UserManagementAPI.Data;
using UserManagementAPI.Entities;
using UserManagementAPI.Exceptions;
using UserManagementAPI.Models;

namespace UserManagementAPI.Services;

public class UserService : IUserService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<UserService> _logger;

    public UserService(ApplicationDbContext context, ILogger<UserService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IEnumerable<User>> GetAllUsersAsync()
    {
        try
        {
            _logger.LogInformation("Retrieving all users");
            return await _context.Users
                .AsNoTracking()
                .OrderBy(u => u.Id)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving all users");
            throw;
        }
    }

    public async Task<User?> GetUserByIdAsync(int id)
    {
        try
        {
            if (id <= 0)
            {
                _logger.LogWarning("Invalid user ID: {UserId}", id);
                throw new UserValidationException("User ID must be greater than zero");
            }

            _logger.LogInformation("Retrieving user with ID: {UserId}", id);
            return await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == id);
        }
        catch (UserValidationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while retrieving user with ID: {UserId}", id);
            throw;
        }
    }

    public async Task<User> CreateUserAsync(CreateUserRequest createUserDto)
    {
        try
        {
            _logger.LogInformation("Creating new user with email: {Email}", createUserDto.Email);

            ValidateUserData(createUserDto.FirstName, createUserDto.LastName, createUserDto.Email);

            if (await EmailExistsAsync(createUserDto.Email))
            {
                _logger.LogWarning("Attempt to create user with duplicate email: {Email}", createUserDto.Email);
                throw new DuplicateEmailException(createUserDto.Email);
            }

            var user = new User
            {
                FirstName = createUserDto.FirstName.Trim(),
                LastName = createUserDto.LastName.Trim(),
                Email = createUserDto.Email.Trim().ToLowerInvariant(),
                PhoneNumber = createUserDto.PhoneNumber?.Trim(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = null
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully created user with ID: {UserId}", user.Id);
            return user;
        }
        catch (DuplicateEmailException)
        {
            throw;
        }
        catch (UserValidationException)
        {
            throw;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error occurred while creating user");
            throw new UserValidationException("Failed to create user due to database error", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while creating user");
            throw;
        }
    }

    public async Task<User?> UpdateUserAsync(int id, UpdateUserRequest updateUserDto)
    {
        try
        {
            if (id <= 0)
            {
                _logger.LogWarning("Invalid user ID: {UserId}", id);
                throw new UserValidationException("User ID must be greater than zero");
            }

            _logger.LogInformation("Updating user with ID: {UserId}", id);

            ValidateUserData(updateUserDto.FirstName, updateUserDto.LastName, updateUserDto.Email);

            var existingUser = await _context.Users.FindAsync(id);

            if (existingUser == null)
            {
                _logger.LogWarning("User with ID {UserId} not found for update", id);
                throw new UserNotFoundException(id);
            }

            if (await EmailExistsAsync(updateUserDto.Email, id))
            {
                _logger.LogWarning("Attempt to update user with duplicate email: {Email}", updateUserDto.Email);
                throw new DuplicateEmailException(updateUserDto.Email);
            }

            existingUser.FirstName = updateUserDto.FirstName.Trim();
            existingUser.LastName = updateUserDto.LastName.Trim();
            existingUser.Email = updateUserDto.Email.Trim().ToLowerInvariant();
            existingUser.PhoneNumber = updateUserDto.PhoneNumber?.Trim();
            existingUser.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully updated user with ID: {UserId}", id);
            return existingUser;
        }
        catch (UserNotFoundException)
        {
            throw;
        }
        catch (DuplicateEmailException)
        {
            throw;
        }
        catch (UserValidationException)
        {
            throw;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogError(ex, "Concurrency error occurred while updating user with ID: {UserId}", id);
            
            if (!await UserExistsAsync(id))
            {
                throw new UserNotFoundException(id);
            }
            throw new UserValidationException("The user was modified by another process. Please try again.", ex);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error occurred while updating user with ID: {UserId}", id);
            throw new UserValidationException("Failed to update user due to database error", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while updating user with ID: {UserId}", id);
            throw;
        }
    }

    public async Task<bool> DeleteUserAsync(int id)
    {
        try
        {
            if (id <= 0)
            {
                _logger.LogWarning("Invalid user ID: {UserId}", id);
                throw new UserValidationException("User ID must be greater than zero");
            }

            _logger.LogInformation("Deleting user with ID: {UserId}", id);

            var user = await _context.Users.FindAsync(id);

            if (user == null)
            {
                _logger.LogWarning("User with ID {UserId} not found for deletion", id);
                return false;
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Successfully deleted user with ID: {UserId}", id);
            return true;
        }
        catch (UserValidationException)
        {
            throw;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Database error occurred while deleting user with ID: {UserId}", id);
            throw new UserValidationException("Failed to delete user due to database error", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred while deleting user with ID: {UserId}", id);
            throw;
        }
    }

    public async Task<bool> UserExistsAsync(int id)
    {
        try
        {
            return await _context.Users.AnyAsync(e => e.Id == id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while checking if user exists with ID: {UserId}", id);
            throw;
        }
    }

    public async Task<bool> EmailExistsAsync(string email, int? excludeUserId = null)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            var normalizedEmail = email.Trim().ToLowerInvariant();

            if (excludeUserId.HasValue)
            {
                return await _context.Users
                    .AnyAsync(u => u.Email == normalizedEmail && u.Id != excludeUserId.Value);
            }

            return await _context.Users.AnyAsync(u => u.Email == normalizedEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while checking if email exists: {Email}", email);
            throw;
        }
    }

    private void ValidateUserData(string firstName, string lastName, string email)
    {
        if (string.IsNullOrWhiteSpace(firstName))
        {
            throw new UserValidationException("First name cannot be empty");
        }

        if (string.IsNullOrWhiteSpace(lastName))
        {
            throw new UserValidationException("Last name cannot be empty");
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            throw new UserValidationException("Email cannot be empty");
        }

        if (!IsValidEmail(email))
        {
            throw new UserValidationException("Invalid email format");
        }

        if (firstName.Trim().Length > 100)
        {
            throw new UserValidationException("First name cannot exceed 100 characters");
        }

        if (lastName.Trim().Length > 100)
        {
            throw new UserValidationException("Last name cannot exceed 100 characters");
        }

        if (email.Trim().Length > 255)
        {
            throw new UserValidationException("Email cannot exceed 255 characters");
        }
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;

        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email.Trim();
        }
        catch
        {
            return false;
        }
    }
}
