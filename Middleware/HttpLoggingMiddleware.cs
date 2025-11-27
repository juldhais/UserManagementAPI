using System.Diagnostics;
using System.Text;

namespace UserManagementAPI.Middleware;

public class HttpLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<HttpLoggingMiddleware> _logger;
    private readonly HashSet<string> _sensitiveHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization",
        "Cookie",
        "Set-Cookie",
        "X-API-Key",
        "X-Auth-Token"
    };

    public HttpLoggingMiddleware(RequestDelegate next, ILogger<HttpLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString();
        
        context.Items["RequestId"] = requestId;

        await LogRequestAsync(context, requestId);

        var originalResponseBodyStream = context.Response.Body;

        using var responseBodyStream = new MemoryStream();
        context.Response.Body = responseBodyStream;

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, 
                "Unhandled exception occurred. RequestId: {RequestId}, Method: {Method}, Path: {Path}",
                requestId, context.Request.Method, context.Request.Path);
            throw;
        }
        finally
        {
            stopwatch.Stop();
            await LogResponseAsync(context, requestId, stopwatch.ElapsedMilliseconds);

            await responseBodyStream.CopyToAsync(originalResponseBodyStream);
        }
    }

    private async Task LogRequestAsync(HttpContext context, string requestId)
    {
        try
        {
            var request = context.Request;
            
            request.EnableBuffering();

            var requestBody = string.Empty;
            if (request.ContentLength > 0 && request.ContentLength < 10000)
            {
                using var reader = new StreamReader(
                    request.Body,
                    Encoding.UTF8,
                    detectEncodingFromByteOrderMarks: false,
                    bufferSize: 1024,
                    leaveOpen: true);
                
                requestBody = await reader.ReadToEndAsync();
                request.Body.Position = 0;
            }

            var headers = GetSafeHeaders(request.Headers);

            _logger.LogInformation(
                "HTTP Request: {RequestId} {Method} {Scheme}://{Host}{Path}{QueryString} | Headers: {Headers} | Body: {Body}",
                requestId,
                request.Method,
                request.Scheme,
                request.Host,
                request.Path,
                request.QueryString,
                headers,
                string.IsNullOrEmpty(requestBody) ? "(empty)" : requestBody);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging request. RequestId: {RequestId}", requestId);
        }
    }

    private async Task LogResponseAsync(HttpContext context, string requestId, long elapsedMilliseconds)
    {
        try
        {
            var response = context.Response;
            
            response.Body.Seek(0, SeekOrigin.Begin);
            
            var responseBody = string.Empty;
            if (response.Body.Length > 0 && response.Body.Length < 10000)
            {
                using var reader = new StreamReader(response.Body, Encoding.UTF8, leaveOpen: true);
                responseBody = await reader.ReadToEndAsync();
                response.Body.Seek(0, SeekOrigin.Begin);
            }

            var headers = GetSafeHeaders(response.Headers);

            var logLevel = response.StatusCode >= 500 
                ? LogLevel.Error 
                : response.StatusCode >= 400 
                    ? LogLevel.Warning 
                    : LogLevel.Information;

            _logger.Log(logLevel,
                "HTTP Response: {RequestId} {StatusCode} | Duration: {Duration}ms | Headers: {Headers} | Body: {Body}",
                requestId,
                response.StatusCode,
                elapsedMilliseconds,
                headers,
                string.IsNullOrEmpty(responseBody) ? "(empty)" : responseBody);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging response. RequestId: {RequestId}", requestId);
        }
    }

    private string GetSafeHeaders(IHeaderDictionary headers)
    {
        var safeHeaders = headers
            .Where(h => !_sensitiveHeaders.Contains(h.Key))
            .Select(h => $"{h.Key}={string.Join(",", h.Value)}");

        var maskedHeaders = headers
            .Where(h => _sensitiveHeaders.Contains(h.Key))
            .Select(h => $"{h.Key}=***REDACTED***");

        return string.Join("; ", safeHeaders.Concat(maskedHeaders));
    }
}
