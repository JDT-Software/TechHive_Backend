using Microsoft.EntityFrameworkCore;
using UserManagementAPI.Data;
using UserManagementAPI.Models;

namespace UserManagementAPI.Services
{
    public class UserService : IUserService
    {
        private readonly UserContext _context;
        private readonly ILogger<UserService> _logger;
        private const int DEFAULT_PAGE_SIZE = 50;
        private const int MAX_PAGE_SIZE = 100;

        public UserService(UserContext context, ILogger<UserService> logger)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<IEnumerable<User>> GetAllUsersAsync()
        {
            try
            {
                _logger.LogInformation("Retrieving all users");
                
                var users = await _context.Users
                    .OrderBy(u => u.LastName)
                    .ThenBy(u => u.FirstName)
                    .Take(MAX_PAGE_SIZE) // Prevent performance issues with large datasets
                    .ToListAsync();

                _logger.LogInformation("Successfully retrieved {UserCount} users", users.Count);
                return users;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving all users");
                throw new ApplicationException("Failed to retrieve users", ex);
            }
        }

        public async Task<User?> GetUserByIdAsync(int id)
        {
            try
            {
                if (id <= 0)
                {
                    _logger.LogWarning("Invalid user ID provided: {UserId}", id);
                    return null;
                }

                _logger.LogInformation("Retrieving user with ID: {UserId}", id);
                
                var user = await _context.Users.FindAsync(id);
                
                if (user == null)
                {
                    _logger.LogWarning("User with ID {UserId} not found", id);
                }
                else
                {
                    _logger.LogInformation("Successfully retrieved user: {UserEmail}", user.Email);
                }

                return user;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving user with ID {UserId}", id);
                throw new ApplicationException($"Failed to retrieve user with ID {id}", ex);
            }
        }

        public async Task<User?> GetUserByEmailAsync(string email)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(email))
                {
                    _logger.LogWarning("Empty or null email provided");
                    return null;
                }

                var normalizedEmail = email.Trim().ToLowerInvariant();
                _logger.LogInformation("Retrieving user with email: {Email}", normalizedEmail);
                
                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email.ToLower() == normalizedEmail);
                
                if (user == null)
                {
                    _logger.LogWarning("User with email {Email} not found", normalizedEmail);
                }
                else
                {
                    _logger.LogInformation("Successfully retrieved user by email: {UserEmail}", user.Email);
                }

                return user;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving user with email {Email}", email);
                throw new ApplicationException($"Failed to retrieve user with email {email}", ex);
            }
        }

        public async Task<User> CreateUserAsync(User user)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user), "User cannot be null");
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _logger.LogInformation("Creating new user: {Email}", user.Email);

                // Sanitize inputs
                user.SanitizeInputs();

                // Validate business rules
                await ValidateUserForCreationAsync(user);

                // Set audit fields
                user.CreatedDate = DateTime.UtcNow;
                user.UpdatedDate = null;
                user.Id = 0; // Ensure ID is not set for new users

                _context.Users.Add(user);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation("User created successfully with ID {UserId} and email {Email}", 
                    user.Id, user.Email);
                
                return user;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error occurred while creating user with email {Email}", user?.Email);
                throw new ApplicationException("Failed to create user", ex);
            }
        }

        public async Task<User?> UpdateUserAsync(int id, User user)
        {
            if (user == null)
            {
                throw new ArgumentNullException(nameof(user), "User cannot be null");
            }

            if (id <= 0)
            {
                throw new ArgumentException("Invalid user ID", nameof(id));
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _logger.LogInformation("Updating user with ID: {UserId}", id);

                var existingUser = await _context.Users.FindAsync(id);
                if (existingUser == null)
                {
                    _logger.LogWarning("User with ID {UserId} not found for update", id);
                    return null;
                }

                // Sanitize inputs
                user.SanitizeInputs();

                // Validate business rules
                await ValidateUserForUpdateAsync(user, id);

                // Handle concurrency
                if (user.RowVersion != null && !user.RowVersion.SequenceEqual(existingUser.RowVersion ?? Array.Empty<byte>()))
                {
                    throw new DbUpdateConcurrencyException("User has been modified by another process");
                }

                // Update properties (preserving audit fields)
                existingUser.FirstName = user.FirstName;
                existingUser.LastName = user.LastName;
                existingUser.Email = user.Email;
                existingUser.PhoneNumber = user.PhoneNumber;
                existingUser.Department = user.Department;
                existingUser.Position = user.Position;
                existingUser.HireDate = user.HireDate;
                existingUser.IsActive = user.IsActive;
                existingUser.UpdatedDate = DateTime.UtcNow;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation("User updated successfully with ID {UserId}", id);
                return existingUser;
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();
                _logger.LogWarning("Concurrency conflict while updating user with ID {UserId}", id);
                throw;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error occurred while updating user with ID {UserId}", id);
                throw new ApplicationException($"Failed to update user with ID {id}", ex);
            }
        }

        public async Task<bool> DeleteUserAsync(int id)
        {
            if (id <= 0)
            {
                _logger.LogWarning("Invalid user ID provided for deletion: {UserId}", id);
                return false;
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _logger.LogInformation("Deleting user with ID: {UserId}", id);

                var user = await _context.Users.FindAsync(id);
                if (user == null)
                {
                    _logger.LogWarning("User with ID {UserId} not found for deletion", id);
                    return false;
                }

                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                _logger.LogInformation("User deleted successfully with ID {UserId}", id);
                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(ex, "Error occurred while deleting user with ID {UserId}", id);
                throw new ApplicationException($"Failed to delete user with ID {id}", ex);
            }
        }

        public async Task<bool> UserExistsAsync(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return false;
                }

                return await _context.Users.AnyAsync(u => u.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while checking if user exists with ID {UserId}", id);
                throw new ApplicationException($"Failed to check if user exists with ID {id}", ex);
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
                var query = _context.Users.Where(u => u.Email.ToLower() == normalizedEmail);
                
                if (excludeUserId.HasValue)
                {
                    query = query.Where(u => u.Id != excludeUserId.Value);
                }

                return await query.AnyAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while checking if email exists: {Email}", email);
                throw new ApplicationException($"Failed to check if email exists: {email}", ex);
            }
        }

        public async Task<IEnumerable<User>> GetUsersByDepartmentAsync(string department)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(department))
                {
                    _logger.LogWarning("Empty department provided");
                    return Enumerable.Empty<User>();
                }

                var normalizedDepartment = department.Trim();
                _logger.LogInformation("Retrieving users by department: {Department}", normalizedDepartment);

                var users = await _context.Users
                    .Where(u => u.Department.ToLower() == normalizedDepartment.ToLower())
                    .OrderBy(u => u.LastName)
                    .ThenBy(u => u.FirstName)
                    .Take(MAX_PAGE_SIZE)
                    .ToListAsync();

                _logger.LogInformation("Successfully retrieved {UserCount} users for department {Department}", 
                    users.Count, normalizedDepartment);

                return users;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving users by department: {Department}", department);
                throw new ApplicationException($"Failed to retrieve users by department: {department}", ex);
            }
        }

        public async Task<IEnumerable<User>> GetActiveUsersAsync()
        {
            try
            {
                _logger.LogInformation("Retrieving active users");

                var users = await _context.Users
                    .Where(u => u.IsActive)
                    .OrderBy(u => u.LastName)
                    .ThenBy(u => u.FirstName)
                    .Take(MAX_PAGE_SIZE)
                    .ToListAsync();

                _logger.LogInformation("Successfully retrieved {UserCount} active users", users.Count);
                return users;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while retrieving active users");
                throw new ApplicationException("Failed to retrieve active users", ex);
            }
        }

        private async Task ValidateUserForCreationAsync(User user)
        {
            // Check for duplicate email
            if (await EmailExistsAsync(user.Email))
            {
                throw new InvalidOperationException($"A user with email '{user.Email}' already exists");
            }

            // Additional business rule validations
            if (user.HireDate.HasValue && user.HireDate.Value > DateTime.Today)
            {
                throw new InvalidOperationException("Hire date cannot be in the future");
            }
        }

        private async Task ValidateUserForUpdateAsync(User user, int userId)
        {
            // Check for duplicate email (excluding current user)
            if (await EmailExistsAsync(user.Email, userId))
            {
                throw new InvalidOperationException($"Another user with email '{user.Email}' already exists");
            }

            // Additional business rule validations
            if (user.HireDate.HasValue && user.HireDate.Value > DateTime.Today)
            {
                throw new InvalidOperationException("Hire date cannot be in the future");
            }
        }
    }
}