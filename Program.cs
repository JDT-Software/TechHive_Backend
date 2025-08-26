using Microsoft.EntityFrameworkCore;
using UserManagementAPI.Data;
using UserManagementAPI.Services;
using UserManagementAPI.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();

// Add Entity Framework with In-Memory Database (can be changed to SQL Server later)
builder.Services.AddDbContext<UserContext>(options =>
    options.UseInMemoryDatabase("UserManagementDB"));

// Add custom services
builder.Services.AddScoped<IUserService, UserService>();

// Add API Explorer services for Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() 
    { 
        Title = "User Management API", 
        Version = "v1",
        Description = "API for managing user records for TechHive Solutions with comprehensive middleware"
    });
    
    // Add security definition for API key authentication
    c.AddSecurityDefinition("ApiKey", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.ApiKey,
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Name = "X-API-Key",
        Description = "API Key needed to access the endpoints. Use one of: TechHive-Admin-Token-2024, TechHive-HR-Token-2024, TechHive-IT-Token-2024, TechHive-Manager-Token-2024"
    });

    c.AddSecurityRequirement(new Microsoft.OpenApi.Models.OpenApiSecurityRequirement
    {
        {
            new Microsoft.OpenApi.Models.OpenApiSecurityScheme
            {
                Reference = new Microsoft.OpenApi.Models.OpenApiReference
                {
                    Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme,
                    Id = "ApiKey"
                }
            },
            Array.Empty<string>()
        }
    });
});

// Add CORS policy for frontend integration
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Enhanced logging configuration
builder.Services.AddLogging(logging =>
{
    logging.ClearProviders();
    logging.AddConsole();
    logging.AddDebug();
    logging.SetMinimumLevel(LogLevel.Information);
});

var app = builder.Build();

// Configure the HTTP request pipeline in the correct order
// IMPORTANT: Middleware order matters!

// 1. Error handling middleware must be first to catch all exceptions
app.UseMiddleware<GlobalErrorHandlingMiddleware>();

// 2. HTTPS redirection (before authentication)
app.UseHttpsRedirection();

// 3. CORS (before authentication)
app.UseCors("AllowAll");

// 4. Authentication middleware (after CORS, before authorization)
app.UseMiddleware<TokenAuthenticationMiddleware>();

// 5. Authorization (built-in ASP.NET Core middleware)
app.UseAuthorization();

// 6. Request/Response logging middleware (after auth, before controllers)
app.UseMiddleware<RequestResponseLoggingMiddleware>();

// 7. Development-specific middleware
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "User Management API v1");
        c.RoutePrefix = string.Empty; // Serve Swagger UI at the app's root
        c.DocumentTitle = "TechHive User Management API - Swagger UI";
    });
}

// 8. Controller mapping (must be last)
app.MapControllers();

// Seed some initial data for development
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<UserContext>();
    var seedLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    
    try
    {
        DataSeeder.SeedData(context);
        seedLogger.LogInformation("Database seeded successfully");
    }
    catch (Exception ex)
    {
        seedLogger.LogError(ex, "An error occurred while seeding the database");
    }
}

// Log startup information
var logger = app.Services.GetRequiredService<ILogger<Program>>();
logger.LogInformation("=== TechHive User Management API Starting ===");
logger.LogInformation("Environment: {Environment}", app.Environment.EnvironmentName);
logger.LogInformation("Middleware Pipeline: Error Handling → CORS → Authentication → Logging → Controllers");
logger.LogInformation("Valid API Tokens: TechHive-Admin-Token-2024, TechHive-HR-Token-2024, TechHive-IT-Token-2024, TechHive-Manager-Token-2024");

app.Run();