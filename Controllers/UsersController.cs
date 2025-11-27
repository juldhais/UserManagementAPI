using Microsoft.AspNetCore.Mvc;
using UserManagementAPI.Entities;
using UserManagementAPI.Exceptions;
using UserManagementAPI.Models;
using UserManagementAPI.Services;

namespace UserManagementAPI.Controllers;

/// <summary>
/// User management endpoints (requires authentication)
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILogger<UsersController> _logger;

    public UsersController(IUserService userService, ILogger<UsersController> logger)
    {
        _userService = userService;
        _logger = logger;
    }

    /// <summary>
    /// Retrieve all users
    /// </summary>
    /// <returns>List of all users</returns>
    /// <remarks>
    /// Requires a valid JWT token in the Authorization header.
    /// 
    /// Sample request:
    /// 
    ///     GET /api/users
    ///     Authorization: Bearer {your-token}
    /// 
    /// </remarks>
    /// <response code="200">Returns the list of users</response>
    /// <response code="401">If authentication token is missing or invalid</response>
    /// <response code="500">If an internal server error occurs</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<User>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<IEnumerable<User>>> GetUsers()
    {
        var users = await _userService.GetAllUsersAsync();
        return Ok(users);
    }

    /// <summary>
    /// Retrieve a specific user by ID
    /// </summary>
    /// <param name="id">The user ID</param>
    /// <returns>User details</returns>
    /// <remarks>
    /// Requires a valid JWT token in the Authorization header.
    /// 
    /// Sample request:
    /// 
    ///     GET /api/users/1
    ///     Authorization: Bearer {your-token}
    /// 
    /// </remarks>
    /// <response code="200">Returns the user details</response>
    /// <response code="400">If the user ID is invalid</response>
    /// <response code="401">If authentication token is missing or invalid</response>
    /// <response code="404">If the user is not found</response>
    /// <response code="500">If an internal server error occurs</response>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(User), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<User>> GetUser(int id)
    {
        var user = await _userService.GetUserByIdAsync(id);

        if (user == null)
        {
            return NotFound(new { error = $"User with ID {id} not found." });
        }

        return Ok(user);
    }

    /// <summary>
    /// Create a new user
    /// </summary>
    /// <param name="createUserDto">User creation details</param>
    /// <returns>Created user details</returns>
    /// <remarks>
    /// Requires a valid JWT token in the Authorization header.
    /// 
    /// Sample request:
    /// 
    ///     POST /api/users
    ///     Authorization: Bearer {your-token}
    ///     {
    ///        "firstName": "Jane",
    ///        "lastName": "Smith",
    ///        "email": "jane.smith@example.com",
    ///        "phoneNumber": "+9876543210"
    ///     }
    /// 
    /// </remarks>
    /// <response code="201">Returns the created user</response>
    /// <response code="400">If the request data is invalid</response>
    /// <response code="401">If authentication token is missing or invalid</response>
    /// <response code="409">If a user with the email already exists</response>
    /// <response code="500">If an internal server error occurs</response>
    [HttpPost]
    [ProducesResponseType(typeof(User), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<User>> CreateUser([FromBody] CreateUserRequest createUserDto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var createdUser = await _userService.CreateUserAsync(createUserDto);
        return CreatedAtAction(nameof(GetUser), new { id = createdUser.Id }, createdUser);
    }

    /// <summary>
    /// Update an existing user
    /// </summary>
    /// <param name="id">The user ID to update</param>
    /// <param name="updateUserDto">Updated user details</param>
    /// <returns>Updated user details</returns>
    /// <remarks>
    /// Requires a valid JWT token in the Authorization header.
    /// 
    /// Sample request:
    /// 
    ///     PUT /api/users/1
    ///     Authorization: Bearer {your-token}
    ///     {
    ///        "firstName": "Jane",
    ///        "lastName": "Smith-Updated",
    ///        "email": "jane.updated@example.com",
    ///        "phoneNumber": "+1111111111"
    ///     }
    /// 
    /// </remarks>
    /// <response code="200">Returns the updated user</response>
    /// <response code="400">If the request data is invalid</response>
    /// <response code="401">If authentication token is missing or invalid</response>
    /// <response code="404">If the user is not found</response>
    /// <response code="409">If a user with the updated email already exists</response>
    /// <response code="500">If an internal server error occurs</response>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(User), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> UpdateUser(int id, [FromBody] UpdateUserRequest updateUserDto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var updatedUser = await _userService.UpdateUserAsync(id, updateUserDto);
        return Ok(updatedUser);
    }

    /// <summary>
    /// Delete a user by ID
    /// </summary>
    /// <param name="id">The user ID to delete</param>
    /// <returns>No content on success</returns>
    /// <remarks>
    /// Requires a valid JWT token in the Authorization header.
    /// 
    /// Sample request:
    /// 
    ///     DELETE /api/users/1
    ///     Authorization: Bearer {your-token}
    /// 
    /// </remarks>
    /// <response code="204">User successfully deleted</response>
    /// <response code="400">If the user ID is invalid</response>
    /// <response code="401">If authentication token is missing or invalid</response>
    /// <response code="404">If the user is not found</response>
    /// <response code="500">If an internal server error occurs</response>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var result = await _userService.DeleteUserAsync(id);

        if (!result)
        {
            return NotFound(new { error = $"User with ID {id} not found." });
        }

        return NoContent();
    }
}
