using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserManagementAPI.Models;
using UserManagementAPI.Services;
using System.ComponentModel.DataAnnotations;

namespace UserManagementAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Produces("application/json")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;
        private readonly ILogger<UsersController> _logger;

        public UsersController(IUserService userService, ILogger<UsersController> logger)
        {
            _userService = userService ?? throw new ArgumentNullException(nameof(userService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        /// <summary>
        /// Get all users with optional department filter
        /// </summary>
        /// <param name="department">Optional department filter</param>
        /// <returns>List of users</returns>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<User>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<User>>> GetUsers([FromQuery] string? department = null)
        {
            try
            {
                _logger.LogInformation("GET /api/users called with department filter: {Department}", department ?? "None");

                IEnumerable<User> users;

                if (!string.IsNullOrWhiteSpace(department))
                {
                    users = await _userService.GetUsersByDepartmentAsync(department);
                }
                else
                {
                    users = await _userService.GetAllUsersAsync();
                }

                _logger.LogInformation("Successfully returned {UserCount} users", users.Count());
                return Ok(users);
            }
            catch (ApplicationException ex)
            {
                _logger.LogError(ex, "Application error occurred while retrieving users");
                return StatusCode(500, new { error = "Failed to retrieve users", details = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while retrieving users");
                return StatusCode(500, new { error = "An unexpected error occurred while retrieving users" });
            }
        }

        /// <summary>
        /// Get active users only
        /// </summary>
        /// <returns>List of active users</returns>
        [HttpGet("active")]
        [ProducesResponseType(typeof(IEnumerable<User>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<User>>> GetActiveUsers()
        {
            try
            {
                _logger.LogInformation("GET /api/users/active called");
                
                var users = await _userService.GetActiveUsersAsync();
                
                _logger.LogInformation("Successfully returned {UserCount} active users", users.Count());
                return Ok(users);
            }
            catch (ApplicationException ex)
            {
                _logger.LogError(ex, "Application error occurred while retrieving active users");
                return StatusCode(500, new { error = "Failed to retrieve active users", details = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while retrieving active users");
                return StatusCode(500, new { error = "An unexpected error occurred while retrieving active users" });
            }
        }

        /// <summary>
        /// Get user by ID
        /// </summary>
        /// <param name="id">User ID</param>
        /// <returns>User details</returns>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(User), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<User>> GetUser(int id)
        {
            try
            {
                if (id <= 0)
                {
                    _logger.LogWarning("Invalid user ID provided: {UserId}", id);
                    return BadRequest(new { error = "User ID must be a positive integer" });
                }

                _logger.LogInformation("GET /api/users/{UserId} called", id);

                var user = await _userService.GetUserByIdAsync(id);

                if (user == null)
                {
                    _logger.LogWarning("User with ID {UserId} not found", id);
                    return NotFound(new { error = $"User with ID {id} not found" });
                }

                _logger.LogInformation("Successfully returned user with ID {UserId}", id);
                return Ok(user);
            }
            catch (ApplicationException ex)
            {
                _logger.LogError(ex, "Application error occurred while retrieving user with ID {UserId}", id);
                return StatusCode(500, new { error = "Failed to retrieve user", details = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while retrieving user with ID {UserId}", id);
                return StatusCode(500, new { error = "An unexpected error occurred while retrieving the user" });
            }
        }

        /// <summary>
        /// Get user by email
        /// </summary>
        /// <param name="email">User email</param>
        /// <returns>User details</returns>
        [HttpGet("email/{email}")]
        [ProducesResponseType(typeof(User), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<User>> GetUserByEmail(string email)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email))
                {
                    _logger.LogWarning("Empty or null email provided");
                    return BadRequest(new { error = "Email is required and cannot be empty" });
                }

                _logger.LogInformation("GET /api/users/email/{Email} called", email);

                var user = await _userService.GetUserByEmailAsync(email);

                if (user == null)
                {
                    _logger.LogWarning("User with email {Email} not found", email);
                    return NotFound(new { error = $"User with email '{email}' not found" });
                }

                _logger.LogInformation("Successfully returned user with email {Email}", email);
                return Ok(user);
            }
            catch (ApplicationException ex)
            {
                _logger.LogError(ex, "Application error occurred while retrieving user with email {Email}", email);
                return StatusCode(500, new { error = "Failed to retrieve user", details = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while retrieving user with email {Email}", email);
                return StatusCode(500, new { error = "An unexpected error occurred while retrieving the user" });
            }
        }

        /// <summary>
        /// Create a new user
        /// </summary>
        /// <param name="user">User details</param>
        /// <returns>Created user</returns>
        [HttpPost]
        [ProducesResponseType(typeof(User), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<User>> CreateUser([FromBody] User user)
        {
            try
            {
                if (user == null)
                {
                    _logger.LogWarning("Null user object provided for creation");
                    return BadRequest(new { error = "User data is required" });
                }

                _logger.LogInformation("POST /api/users called for email: {Email}", user.Email);

                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Invalid model state for user creation: {Email}", user.Email);
                    var errors = ModelState
                        .Where(x => x.Value?.Errors.Count > 0)
                        .ToDictionary(
                            kvp => kvp.Key,
                            kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray()
                        );
                    return BadRequest(new { error = "Validation failed", validationErrors = errors });
                }

                // Additional validation
                var validationContext = new ValidationContext(user);
                var validationResults = new List<ValidationResult>();
                
                if (!Validator.TryValidateObject(user, validationContext, validationResults, true))
                {
                    var customErrors = validationResults.ToDictionary(
                        vr => vr.MemberNames.FirstOrDefault() ?? "Object",
                        vr => vr.ErrorMessage ?? "Validation error"
                    );
                    return BadRequest(new { error = "Custom validation failed", validationErrors = customErrors });
                }

                var createdUser = await _userService.CreateUserAsync(user);

                _logger.LogInformation("Successfully created user with ID {UserId} and email {Email}", 
                    createdUser.Id, createdUser.Email);

                return CreatedAtAction(
                    nameof(GetUser),
                    new { id = createdUser.Id },
                    createdUser);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Business rule violation while creating user: {Email}", user?.Email);
                return Conflict(new { error = ex.Message });
            }
            catch (ApplicationException ex)
            {
                _logger.LogError(ex, "Application error occurred while creating user: {Email}", user?.Email);
                return StatusCode(500, new { error = "Failed to create user", details = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while creating user: {Email}", user?.Email);
                return StatusCode(500, new { error = "An unexpected error occurred while creating the user" });
            }
        }

        /// <summary>
        /// Update an existing user
        /// </summary>
        /// <param name="id">User ID</param>
        /// <param name="user">Updated user details</param>
        /// <returns>Updated user</returns>
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(User), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<User>> UpdateUser(int id, [FromBody] User user)
        {
            try
            {
                if (id <= 0)
                {
                    _logger.LogWarning("Invalid user ID provided for update: {UserId}", id);
                    return BadRequest(new { error = "User ID must be a positive integer" });
                }

                if (user == null)
                {
                    _logger.LogWarning("Null user object provided for update of ID: {UserId}", id);
                    return BadRequest(new { error = "User data is required" });
                }

                _logger.LogInformation("PUT /api/users/{UserId} called", id);

                if (!ModelState.IsValid)
                {
                    _logger.LogWarning("Invalid model state for user update: {UserId}", id);
                    var errors = ModelState
                        .Where(x => x.Value?.Errors.Count > 0)
                        .ToDictionary(
                            kvp => kvp.Key,
                            kvp => kvp.Value?.Errors.Select(e => e.ErrorMessage).ToArray()
                        );
                    return BadRequest(new { error = "Validation failed", validationErrors = errors });
                }

                // Additional validation
                var validationContext = new ValidationContext(user);
                var validationResults = new List<ValidationResult>();
                
                if (!Validator.TryValidateObject(user, validationContext, validationResults, true))
                {
                    var customErrors = validationResults.ToDictionary(
                        vr => vr.MemberNames.FirstOrDefault() ?? "Object",
                        vr => vr.ErrorMessage ?? "Validation error"
                    );
                    return BadRequest(new { error = "Custom validation failed", validationErrors = customErrors });
                }

                var updatedUser = await _userService.UpdateUserAsync(id, user);

                if (updatedUser == null)
                {
                    _logger.LogWarning("User with ID {UserId} not found for update", id);
                    return NotFound(new { error = $"User with ID {id} not found" });
                }

                _logger.LogInformation("Successfully updated user with ID {UserId}", id);
                return Ok(updatedUser);
            }
            catch (DbUpdateConcurrencyException ex)
            {
                _logger.LogWarning(ex, "Concurrency conflict while updating user with ID {UserId}", id);
                return Conflict(new { error = "The user has been modified by another process. Please refresh and try again." });
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(ex, "Business rule violation while updating user with ID {UserId}", id);
                return Conflict(new { error = ex.Message });
            }
            catch (ApplicationException ex)
            {
                _logger.LogError(ex, "Application error occurred while updating user with ID {UserId}", id);
                return StatusCode(500, new { error = "Failed to update user", details = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while updating user with ID {UserId}", id);
                return StatusCode(500, new { error = "An unexpected error occurred while updating the user" });
            }
        }

        /// <summary>
        /// Delete a user
        /// </summary>
        /// <param name="id">User ID</param>
        /// <returns>Success or failure</returns>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteUser(int id)
        {
            try
            {
                if (id <= 0)
                {
                    _logger.LogWarning("Invalid user ID provided for deletion: {UserId}", id);
                    return BadRequest(new { error = "User ID must be a positive integer" });
                }

                _logger.LogInformation("DELETE /api/users/{UserId} called", id);

                var result = await _userService.DeleteUserAsync(id);

                if (!result)
                {
                    _logger.LogWarning("User with ID {UserId} not found for deletion", id);
                    return NotFound(new { error = $"User with ID {id} not found" });
                }

                _logger.LogInformation("Successfully deleted user with ID {UserId}", id);
                return NoContent();
            }
            catch (ApplicationException ex)
            {
                _logger.LogError(ex, "Application error occurred while deleting user with ID {UserId}", id);
                return StatusCode(500, new { error = "Failed to delete user", details = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while deleting user with ID {UserId}", id);
                return StatusCode(500, new { error = "An unexpected error occurred while deleting the user" });
            }
        }

        /// <summary>
        /// Check if user exists
        /// </summary>
        /// <param name="id">User ID</param>
        /// <returns>Boolean indicating if user exists</returns>
        [HttpGet("{id}/exists")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<bool>> UserExists(int id)
        {
            try
            {
                if (id <= 0)
                {
                    _logger.LogWarning("Invalid user ID provided for existence check: {UserId}", id);
                    return BadRequest(new { error = "User ID must be a positive integer" });
                }

                _logger.LogInformation("GET /api/users/{UserId}/exists called", id);

                var exists = await _userService.UserExistsAsync(id);
                
                _logger.LogInformation("User existence check for ID {UserId}: {Exists}", id, exists);
                return Ok(exists);
            }
            catch (ApplicationException ex)
            {
                _logger.LogError(ex, "Application error occurred while checking user existence with ID {UserId}", id);
                return StatusCode(500, new { error = "Failed to check user existence", details = ex.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while checking user existence with ID {UserId}", id);
                return StatusCode(500, new { error = "An unexpected error occurred while checking user existence" });
            }
        }
    }
}