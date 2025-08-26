using System.Text.Json;

namespace UserManagementAPI.Middleware
{
    public class TokenAuthenticationMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<TokenAuthenticationMiddleware> _logger;
        private readonly IConfiguration _configuration;

        // In production, these would be stored securely (e.g., database, key vault)
        private readonly HashSet<string> _validTokens;
        private readonly HashSet<string> _publicEndpoints;

        public TokenAuthenticationMiddleware(
            RequestDelegate next, 
            ILogger<TokenAuthenticationMiddleware> logger,
            IConfiguration configuration)
        {
            _next = next;
            _logger = logger;
            _configuration = configuration;

            // Initialize valid tokens (in production, load from secure storage)
            _validTokens = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "TechHive-Admin-Token-2024",
                "TechHive-HR-Token-2024",
                "TechHive-IT-Token-2024",
                "TechHive-Manager-Token-2024"
            };

            // Define public endpoints that don't require authentication
            _publicEndpoints = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "/",
                "/swagger",
                "/swagger/index.html",
                "/swagger/v1/swagger.json",
                "/health",
                "/api/auth/login" // If you add login endpoint later
            };
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var requestId = context.Items["RequestId"]?.ToString() ?? Guid.NewGuid().ToString("N")[..8];

            // Check if endpoint requires authentication
            if (IsPublicEndpoint(context.Request.Path))
            {
                _logger.LogInformation("Public endpoint accessed: {Path} [RequestId: {RequestId}]", 
                    context.Request.Path, requestId);
                await _next(context);
                return;
            }

            // Extract token from request
            var token = ExtractToken(context.Request);
            
            if (string.IsNullOrEmpty(token))
            {
                _logger.LogWarning("Missing authentication token for {Method} {Path} [RequestId: {RequestId}]",
                    context.Request.Method, context.Request.Path, requestId);
                
                await WriteUnauthorizedResponse(context, "Missing authentication token.", requestId);
                return;
            }

            // Validate token
            var validationResult = await ValidateTokenAsync(token, requestId);
            
            if (!validationResult.IsValid)
            {
                _logger.LogWarning("Invalid authentication token for {Method} {Path} [RequestId: {RequestId}]. Reason: {Reason}",
                    context.Request.Method, context.Request.Path, requestId, validationResult.Reason);
                
                await WriteUnauthorizedResponse(context, validationResult.Reason, requestId);
                return;
            }

            // Add user context to the request
            context.Items["UserId"] = validationResult.UserId;
            context.Items["UserRole"] = validationResult.UserRole;

            _logger.LogInformation("Authenticated user {UserId} with role {UserRole} for {Method} {Path} [RequestId: {RequestId}]",
                validationResult.UserId, validationResult.UserRole, context.Request.Method, context.Request.Path, requestId);

            await _next(context);
        }

        private bool IsPublicEndpoint(string path)
        {
            // Check exact matches
            if (_publicEndpoints.Contains(path))
                return true;

            // Check path prefixes for Swagger
            return path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase);
        }

        private static string? ExtractToken(HttpRequest request)
        {
            // Check Authorization header first (Bearer token)
            if (request.Headers.ContainsKey("Authorization"))
            {
                var authHeader = request.Headers["Authorization"].ToString();
                if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                {
                    return authHeader["Bearer ".Length..].Trim();
                }
            }

            // Check X-API-Key header
            if (request.Headers.ContainsKey("X-API-Key"))
            {
                return request.Headers["X-API-Key"].ToString();
            }

            // Check query parameter as fallback (less secure, but useful for testing)
            if (request.Query.ContainsKey("token"))
            {
                return request.Query["token"].ToString();
            }

            return null;
        }

        private async Task<TokenValidationResult> ValidateTokenAsync(string token, string requestId)
        {
            // In production, this would:
            // 1. Validate JWT token signature and expiration
            // 2. Check token against database/cache
            // 3. Load user permissions and roles
            // 4. Handle token refresh logic

            await Task.Delay(1); // Simulate async validation

            if (string.IsNullOrWhiteSpace(token))
            {
                return TokenValidationResult.Invalid("Token is empty or null.");
            }

            if (token.Length < 10)
            {
                return TokenValidationResult.Invalid("Token format is invalid.");
            }

            if (!_validTokens.Contains(token))
            {
                return TokenValidationResult.Invalid("Token is not valid or has been revoked.");
            }

            // Extract user information from token (simplified for demo)
            var (userId, userRole) = GetUserInfoFromToken(token);

            _logger.LogDebug("Token validation successful for user {UserId} [RequestId: {RequestId}]", 
                userId, requestId);

            return TokenValidationResult.Valid(userId, userRole);
        }

        private static (string UserId, string UserRole) GetUserInfoFromToken(string token)
        {
            // In production, this would decode JWT claims or query user database
            return token switch
            {
                "TechHive-Admin-Token-2024" => ("admin", "Administrator"),
                "TechHive-HR-Token-2024" => ("hr_user", "HR"),
                "TechHive-IT-Token-2024" => ("it_user", "IT"),
                "TechHive-Manager-Token-2024" => ("manager", "Manager"),
                _ => ("unknown", "User")
            };
        }

        private static async Task WriteUnauthorizedResponse(HttpContext context, string message, string requestId)
        {
            var errorResponse = new
            {
                StatusCode = 401,
                Error = "Unauthorized",
                Message = message,
                RequestId = requestId,
                Timestamp = DateTime.UtcNow
            };

            var jsonResponse = JsonSerializer.Serialize(errorResponse, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/json";

            await context.Response.WriteAsync(jsonResponse);
        }

        private class TokenValidationResult
        {
            public bool IsValid { get; private set; }
            public string? UserId { get; private set; }
            public string? UserRole { get; private set; }
            public string Reason { get; private set; } = string.Empty;

            private TokenValidationResult() { }

            public static TokenValidationResult Valid(string userId, string userRole)
            {
                return new TokenValidationResult
                {
                    IsValid = true,
                    UserId = userId,
                    UserRole = userRole
                };
            }

            public static TokenValidationResult Invalid(string reason)
            {
                return new TokenValidationResult
                {
                    IsValid = false,
                    Reason = reason
                };
            }
        }
    }
}