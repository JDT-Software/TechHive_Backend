using System.Diagnostics;
using System.Text;

namespace UserManagementAPI.Middleware
{
    public class RequestResponseLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

        public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var stopwatch = Stopwatch.StartNew();
            var requestId = Guid.NewGuid().ToString("N")[..8];
            
            // Add request ID to context for tracking
            context.Items["RequestId"] = requestId;

            // Log incoming request
            await LogRequestAsync(context, requestId);

            // Capture original response body stream
            var originalBodyStream = context.Response.Body;
            
            using var responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            try
            {
                // Continue to next middleware
                await _next(context);
            }
            finally
            {
                stopwatch.Stop();
                
                // Log outgoing response
                await LogResponseAsync(context, requestId, stopwatch.ElapsedMilliseconds);
                
                // Copy response back to original stream
                await responseBody.CopyToAsync(originalBodyStream);
            }
        }

        private async Task LogRequestAsync(HttpContext context, string requestId)
        {
            var request = context.Request;
            var sb = new StringBuilder();

            sb.AppendLine($"=== INCOMING REQUEST [{requestId}] ===");
            sb.AppendLine($"Method: {request.Method}");
            sb.AppendLine($"Path: {request.Path}");
            sb.AppendLine($"Query: {request.QueryString}");
            sb.AppendLine($"User-Agent: {request.Headers["User-Agent"].FirstOrDefault() ?? "N/A"}");
            sb.AppendLine($"Remote IP: {context.Connection.RemoteIpAddress}");
            sb.AppendLine($"Timestamp: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");

            // Log headers (exclude sensitive ones)
            var safeHeaders = request.Headers
                .Where(h => !IsSensitiveHeader(h.Key))
                .Select(h => $"{h.Key}: {string.Join(", ", h.Value.ToArray())}")
                .ToList();

            if (safeHeaders.Any())
            {
                sb.AppendLine("Headers:");
                foreach (var header in safeHeaders)
                {
                    sb.AppendLine($"  {header}");
                }
            }

            // Log request body for POST/PUT operations (if not too large)
            if (ShouldLogRequestBody(request))
            {
                var body = await ReadRequestBodyAsync(request);
                if (!string.IsNullOrEmpty(body) && body.Length < 4096)
                {
                    sb.AppendLine($"Body: {body}");
                }
                else if (body?.Length >= 4096)
                {
                    sb.AppendLine($"Body: [TRUNCATED - Size: {body.Length} bytes]");
                }
            }

            _logger.LogInformation(sb.ToString());
        }

        private async Task LogResponseAsync(HttpContext context, string requestId, long elapsedMs)
        {
            var response = context.Response;
            var sb = new StringBuilder();

            sb.AppendLine($"=== OUTGOING RESPONSE [{requestId}] ===");
            sb.AppendLine($"Status Code: {response.StatusCode}");
            sb.AppendLine($"Content Type: {response.ContentType ?? "N/A"}");
            sb.AppendLine($"Content Length: {response.ContentLength?.ToString() ?? "N/A"}");
            sb.AppendLine($"Duration: {elapsedMs}ms");
            sb.AppendLine($"Timestamp: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");

            // Log response headers (exclude sensitive ones)
            var safeHeaders = response.Headers
                .Where(h => !IsSensitiveHeader(h.Key))
                .Select(h => $"{h.Key}: {string.Join(", ", h.Value.ToArray())}")
                .ToList();

            if (safeHeaders.Any())
            {
                sb.AppendLine("Headers:");
                foreach (var header in safeHeaders)
                {
                    sb.AppendLine($"  {header}");
                }
            }

            // Log response body for error responses or if small enough
            if (ShouldLogResponseBody(response))
            {
                var body = await ReadResponseBodyAsync(context);
                if (!string.IsNullOrEmpty(body) && body.Length < 4096)
                {
                    sb.AppendLine($"Body: {body}");
                }
                else if (body?.Length >= 4096)
                {
                    sb.AppendLine($"Body: [TRUNCATED - Size: {body.Length} bytes]");
                }
            }

            // Determine log level based on status code
            if (response.StatusCode >= 500)
            {
                _logger.LogError(sb.ToString());
            }
            else if (response.StatusCode >= 400)
            {
                _logger.LogWarning(sb.ToString());
            }
            else
            {
                _logger.LogInformation(sb.ToString());
            }
        }

        private static bool IsSensitiveHeader(string headerName)
        {
            var sensitiveHeaders = new[]
            {
                "authorization", "cookie", "set-cookie", "x-api-key", 
                "x-auth-token", "authentication", "proxy-authorization"
            };

            return sensitiveHeaders.Contains(headerName.ToLowerInvariant());
        }

        private static bool ShouldLogRequestBody(HttpRequest request)
        {
            return (request.Method == "POST" || request.Method == "PUT" || request.Method == "PATCH") &&
                   request.ContentType?.Contains("application/json") == true;
        }

        private static bool ShouldLogResponseBody(HttpResponse response)
        {
            return response.StatusCode >= 400 || // Log error responses
                   (response.ContentType?.Contains("application/json") == true && response.ContentLength < 4096);
        }

        private static async Task<string> ReadRequestBodyAsync(HttpRequest request)
        {
            request.EnableBuffering();
            
            using var reader = new StreamReader(
                request.Body,
                encoding: Encoding.UTF8,
                detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024,
                leaveOpen: true);
            
            var body = await reader.ReadToEndAsync();
            request.Body.Position = 0;
            
            return body;
        }

        private static async Task<string> ReadResponseBodyAsync(HttpContext context)
        {
            context.Response.Body.Seek(0, SeekOrigin.Begin);
            
            using var reader = new StreamReader(context.Response.Body, Encoding.UTF8, leaveOpen: true);
            var body = await reader.ReadToEndAsync();
            
            context.Response.Body.Seek(0, SeekOrigin.Begin);
            
            return body;
        }
    }
}