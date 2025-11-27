using Microsoft.AspNetCore.Mvc;
using UserManagementAPI.Models;
using UserManagementAPI.Services;

namespace UserManagementAPI.Controllers;

/// <summary>
/// Authentication and registration endpoints
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ITokenService _tokenService;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        IUserService userService,
        ITokenService tokenService,
        ILogger<AuthController> logger)
    {
        _userService = userService;
        _tokenService = tokenService;
        _logger = logger;
    }

    /// <summary>
    /// Authenticate a user and return a JWT token
    /// </summary>
    /// <param name="request">Login credentials containing email</param>
    /// <returns>JWT token and user information</returns>
    /// <remarks>
    /// Sample request:
    /// 
    ///     POST /api/auth/login
    ///     {
    ///        "email": "john.doe@example.com"
    ///     }
    ///     
    /// For demonstration purposes, this validates the user exists by email.
    /// In production, you would validate actual credentials (email + password hash).
    /// </remarks>
    /// <response code="200">Returns the JWT token and user details</response>
    /// <response code="400">If the request is invalid</response>
    /// <response code="401">If the credentials are invalid</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        _logger.LogInformation("Login attempt for email: {Email}", request.Email);

        // Get all users and find by email (case-insensitive)
        var users = await _userService.GetAllUsersAsync();
        var user = users.FirstOrDefault(u => 
            u.Email.Equals(request.Email, StringComparison.OrdinalIgnoreCase));

        if (user == null)
        {
            _logger.LogWarning("Login failed: User not found for email: {Email}", request.Email);
            return Unauthorized(new { error = "Invalid credentials." });
        }

        // Generate JWT token
        var token = _tokenService.GenerateToken(
            user.Id,
            user.Email,
            user.FirstName,
            user.LastName);

        _logger.LogInformation("Login successful for user {UserId} ({Email})", user.Id, user.Email);

        return Ok(new LoginResponse
        {
            Token = token,
            UserId = user.Id,
            Email = user.Email,
            FirstName = user.FirstName,
            LastName = user.LastName,
            ExpiresAt = DateTime.UtcNow.AddMinutes(60) // Should match JwtSettings.ExpirationMinutes
        });
    }

    /// <summary>
    /// Register a new user and return a JWT token
    /// </summary>
    /// <param name="createUserDto">User registration details</param>
    /// <returns>JWT token and created user information</returns>
    /// <remarks>
    /// Sample request:
    /// 
    ///     POST /api/auth/register
    ///     {
    ///        "firstName": "John",
    ///        "lastName": "Doe",
    ///        "email": "john.doe@example.com",
    ///        "phoneNumber": "+1234567890"
    ///     }
    /// 
    /// </remarks>
    /// <response code="201">Returns the JWT token and created user details</response>
    /// <response code="400">If the request data is invalid</response>
    /// <response code="409">If a user with the email already exists</response>
    [HttpPost("register")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<LoginResponse>> Register([FromBody] CreateUserRequest createUserDto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        _logger.LogInformation("Registration attempt for email: {Email}", createUserDto.Email);

        var createdUser = await _userService.CreateUserAsync(createUserDto);

        // Generate JWT token
        var token = _tokenService.GenerateToken(
            createdUser.Id,
            createdUser.Email,
            createdUser.FirstName,
            createdUser.LastName);

        _logger.LogInformation("Registration successful for user {UserId} ({Email})", createdUser.Id, createdUser.Email);

        return CreatedAtAction(
            nameof(Login),
            new LoginResponse
            {
                Token = token,
                UserId = createdUser.Id,
                Email = createdUser.Email,
                FirstName = createdUser.FirstName,
                LastName = createdUser.LastName,
                ExpiresAt = DateTime.UtcNow.AddMinutes(60)
            });
    }
}
