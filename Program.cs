using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Serilog;
using UserManagementAPI.Configuration;
using UserManagementAPI.Data;
using UserManagementAPI.Middleware;
using UserManagementAPI.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .CreateLogger();

builder.Host.UseSerilog();

try
{
    Log.Information("Starting web application");

    // Configure JWT Settings
    var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>() 
        ?? throw new InvalidOperationException("JwtSettings configuration is missing");
    builder.Services.AddSingleton(jwtSettings);

    // Add services to the container.
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") 
            ?? "Data Source=usermanagement.db"));

    builder.Services.AddScoped<IUserService, UserService>();
    builder.Services.AddScoped<ITokenService, TokenService>();

    builder.Services.AddControllers();
    
    // Configure OpenAPI
    builder.Services.AddOpenApi();

    var app = builder.Build();

    // Create database if it doesn't exist
    using (var scope = app.Services.CreateScope())
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        dbContext.Database.EnsureCreated();
    }

    // Configure the HTTP request pipeline in the correct order:
    
    // 1. Error-handling middleware FIRST - catches all unhandled exceptions
    app.UseGlobalExceptionHandler();
    
    // 2. Logging middleware NEXT - logs all HTTP requests and responses
    app.UseCustomHttpLogging();
    
    // 3. Authentication middleware - validates JWT tokens
    app.UseTokenValidation();

    // 4. OpenAPI and Scalar UI (available in all environments)
    app.MapOpenApi();
    app.MapScalarApiReference();

    // 5. Standard ASP.NET Core middleware
    app.UseHttpsRedirection();

    app.UseAuthorization();

    app.MapControllers();

    Log.Information("Application started successfully. API documentation available at /scalar/v1");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}
