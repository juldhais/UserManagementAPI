using System.Net;
using System.Text.Json;
using UserManagementAPI.Exceptions;

namespace UserManagementAPI.Middleware;

public class GlobalExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandlerMiddleware(
        RequestDelegate next, 
        ILogger<GlobalExceptionHandlerMiddleware> logger,
        IHostEnvironment environment)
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
            _logger.LogError(ex, "An unhandled exception occurred");
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var response = exception switch
        {
            UserNotFoundException notFoundEx => CreateErrorResponse(
                context,
                notFoundEx.Message,
                (int)HttpStatusCode.NotFound,
                exception),
            
            DuplicateEmailException duplicateEx => CreateErrorResponse(
                context,
                duplicateEx.Message,
                (int)HttpStatusCode.Conflict,
                exception),
            
            UserValidationException validationEx => CreateErrorResponse(
                context,
                validationEx.Message,
                (int)HttpStatusCode.BadRequest,
                exception),
            
            ArgumentException argEx => CreateErrorResponse(
                context,
                argEx.Message,
                (int)HttpStatusCode.BadRequest,
                exception),
            
            UnauthorizedAccessException => CreateErrorResponse(
                context,
                "Unauthorized access.",
                (int)HttpStatusCode.Unauthorized,
                exception),
            
            _ => CreateErrorResponse(
                context,
                "Internal server error.",
                (int)HttpStatusCode.InternalServerError,
                exception)
        };

        context.Response.StatusCode = response.StatusCode;

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        var jsonResponse = JsonSerializer.Serialize(response, options);

        _logger.LogError(
            "Exception handled: {ExceptionType} | Status: {StatusCode} | Message: {Message} | RequestId: {RequestId}",
            exception.GetType().Name,
            response.StatusCode,
            exception.Message,
            response.RequestId);

        await context.Response.WriteAsync(jsonResponse);
    }

    private ErrorResponse CreateErrorResponse(
        HttpContext context, 
        string errorMessage, 
        int statusCode, 
        Exception exception)
    {
        var requestId = context.Items.TryGetValue("RequestId", out var id) 
            ? id?.ToString() 
            : null;

        return new ErrorResponse
        {
            Error = errorMessage,
            StatusCode = statusCode,
            Details = _environment.IsDevelopment() ? exception.StackTrace : null,
            ExceptionType = _environment.IsDevelopment() ? exception.GetType().Name : null,
            RequestId = requestId,
            Timestamp = DateTime.UtcNow,
            Path = $"{context.Request.Method} {context.Request.Path}"
        };
    }

    private class ErrorResponse
    {
        public string Error { get; set; } = string.Empty;
        public int StatusCode { get; set; }
        public string? Details { get; set; }
        public string? ExceptionType { get; set; }
        public DateTime Timestamp { get; set; }
        public string? RequestId { get; set; }
        public string? Path { get; set; }
    }
}
