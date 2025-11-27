namespace UserManagementAPI.Models;

/// <summary>
/// Login/Register response model
/// </summary>
public class LoginResponse
{
    /// <summary>
    /// JWT authentication token
    /// </summary>
    public required string Token { get; set; }
    
    /// <summary>
    /// User ID
    /// </summary>
    public int UserId { get; set; }
    
    /// <summary>
    /// User's email address
    /// </summary>
    public required string Email { get; set; }
    
    /// <summary>
    /// User's first name
    /// </summary>
    public required string FirstName { get; set; }
    
    /// <summary>
    /// User's last name
    /// </summary>
    public required string LastName { get; set; }
    
    /// <summary>
    /// Token expiration timestamp
    /// </summary>
    public DateTime ExpiresAt { get; set; }
}
