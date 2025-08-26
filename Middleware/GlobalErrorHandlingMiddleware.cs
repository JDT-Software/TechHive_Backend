using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Text.Json;

namespace UserManagementAPI.Middleware
{
    public class GlobalErrorHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalErrorHandlingMiddleware> _logger;
        private readonly IWebHostEnvironment _environment;

        public GlobalErrorHandlingMiddleware(
            RequestDelegate next,
            ILogger<GlobalErrorHandlingMiddleware> logger,
            IWebHostEnvironment environment)
        {
            _next = next;
            _logger = logger;
            _environment = environment;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex);
            }
        }

        private async Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            var requestId = context.Items["RequestId"]?.ToString() ?? Guid.NewGuid().ToString("N")[..8];
            
            _logger.LogError(exception, 
                "Unhandled exception occurred. RequestId: {RequestId}, Method: {Method}, Path: {Path}, User: {User}",
                requestId,
                context.Request.Method,
                context.Request.Path,
                context.User.Identity?.Name ?? "Anonymous");

            var errorResponse = CreateErrorResponse(exception, requestId);
            var jsonResponse = JsonSerializer.Serialize(errorResponse, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

            context.Response.ContentType = "application/json";
            context.Response.StatusCode = errorResponse.StatusCode;

            await context.Response.WriteAsync(jsonResponse);
        }

        private ErrorResponse CreateErrorResponse(Exception exception, string requestId)
        {
            return exception switch
            {
                // Validation exceptions
                ArgumentNullException ex => new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.BadRequest,
                    Error = "Bad Request",
                    Message = "A required parameter was not provided.",
                    Details = _environment.IsDevelopment() ? ex.Message : null,
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow
                },

                ArgumentException ex => new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.BadRequest,
                    Error = "Bad Request", 
                    Message = "Invalid parameter provided.",
                    Details = _environment.IsDevelopment() ? ex.Message : null,
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow
                },

                InvalidOperationException ex => new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.Conflict,
                    Error = "Conflict",
                    Message = ex.Message,
                    Details = _environment.IsDevelopment() ? ex.StackTrace : null,
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow
                },

                // Database exceptions
                DbUpdateConcurrencyException ex => new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.Conflict,
                    Error = "Concurrency Conflict",
                    Message = "The resource has been modified by another process. Please refresh and try again.",
                    Details = _environment.IsDevelopment() ? ex.Message : null,
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow
                },

                DbUpdateException ex => new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.Conflict,
                    Error = "Database Conflict",
                    Message = "A database conflict occurred. This may be due to duplicate data or constraint violations.",
                    Details = _environment.IsDevelopment() ? ex.InnerException?.Message ?? ex.Message : null,
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow
                },

                // Authentication/Authorization exceptions
                UnauthorizedAccessException ex => new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.Unauthorized,
                    Error = "Unauthorized",
                    Message = "Access denied. Please provide valid authentication credentials.",
                    Details = _environment.IsDevelopment() ? ex.Message : null,
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow
                },

                // Not found exceptions
                KeyNotFoundException ex => new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.NotFound,
                    Error = "Not Found",
                    Message = "The requested resource was not found.",
                    Details = _environment.IsDevelopment() ? ex.Message : null,
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow
                },

                // Timeout exceptions
                TimeoutException ex => new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.RequestTimeout,
                    Error = "Request Timeout",
                    Message = "The request took too long to complete.",
                    Details = _environment.IsDevelopment() ? ex.Message : null,
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow
                },

                // Generic exceptions (catch-all) - moved ApplicationException here since it inherits from Exception
                _ => new ErrorResponse
                {
                    StatusCode = (int)HttpStatusCode.InternalServerError,
                    Error = "Internal Server Error",
                    Message = "An unexpected error occurred. Please try again later.",
                    Details = _environment.IsDevelopment() ? exception.Message : null,
                    RequestId = requestId,
                    Timestamp = DateTime.UtcNow
                }
            };
        }
    }

    public class ErrorResponse
    {
        public int StatusCode { get; set; }
        public string Error { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public string? Details { get; set; }
        public string RequestId { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
    }
}