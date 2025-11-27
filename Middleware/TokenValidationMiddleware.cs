using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using UserManagementAPI.Configuration;

namespace UserManagementAPI.Middleware;

public class TokenValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<TokenValidationMiddleware> _logger;
    private readonly JwtSettings _jwtSettings;

    private readonly HashSet<string> _excludedPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/api/auth/login",
        "/api/auth/register",
        "/openapi",
        "/scalar"
    };

    public TokenValidationMiddleware(
        RequestDelegate next,
        ILogger<TokenValidationMiddleware> logger,
        JwtSettings jwtSettings)
    {
        _next = next;
        _logger = logger;
        _jwtSettings = jwtSettings;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = context.Items.TryGetValue("RequestId", out var id) 
            ? id?.ToString() 
            : Guid.NewGuid().ToString();

        // Skip token validation for excluded paths
        if (ShouldSkipValidation(context.Request.Path))
        {
            _logger.LogDebug(
                "Skipping token validation for path: {Path} | RequestId: {RequestId}",
                context.Request.Path,
                requestId);
            await _next(context);
            return;
        }

        // Extract token from Authorization header
        var token = ExtractTokenFromHeader(context);

        if (string.IsNullOrEmpty(token))
        {
            _logger.LogWarning(
                "Missing or invalid Authorization header | Path: {Path} | RequestId: {RequestId}",
                context.Request.Path,
                requestId);
            
            await WriteUnauthorizedResponse(context, "Authorization header is missing or invalid.", requestId);
            return;
        }

        // Validate the token
        var (isValid, principal, errorMessage) = ValidateToken(token);

        if (!isValid || principal == null)
        {
            _logger.LogWarning(
                "Token validation failed: {Error} | Path: {Path} | RequestId: {RequestId}",
                errorMessage,
                context.Request.Path,
                requestId);
            
            await WriteUnauthorizedResponse(context, errorMessage ?? "Invalid token.", requestId);
            return;
        }

        // Add user claims to HttpContext
        context.User = principal;

        var userId = principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value 
                     ?? principal.FindFirst("userId")?.Value;
        var email = principal.FindFirst(JwtRegisteredClaimNames.Email)?.Value;

        _logger.LogInformation(
            "Token validated successfully | UserId: {UserId} | Email: {Email} | Path: {Path} | RequestId: {RequestId}",
            userId,
            email,
            context.Request.Path,
            requestId);

        await _next(context);
    }

    private bool ShouldSkipValidation(PathString path)
    {
        return _excludedPaths.Any(excluded => 
            path.StartsWithSegments(excluded, StringComparison.OrdinalIgnoreCase));
    }

    private string? ExtractTokenFromHeader(HttpContext context)
    {
        var authorizationHeader = context.Request.Headers.Authorization.FirstOrDefault();

        if (string.IsNullOrEmpty(authorizationHeader))
        {
            return null;
        }

        // Expected format: "Bearer <token>"
        if (authorizationHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
        {
            return authorizationHeader.Substring("Bearer ".Length).Trim();
        }

        return null;
    }

    private (bool IsValid, System.Security.Claims.ClaimsPrincipal? Principal, string? ErrorMessage) ValidateToken(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_jwtSettings.SecretKey);

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = _jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero // No tolerance for expired tokens
            };

            var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);

            // Ensure it's a JWT token
            if (validatedToken is not JwtSecurityToken jwtToken ||
                !jwtToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.OrdinalIgnoreCase))
            {
                return (false, null, "Invalid token algorithm.");
            }

            return (true, principal, null);
        }
        catch (SecurityTokenExpiredException)
        {
            return (false, null, "Token has expired.");
        }
        catch (SecurityTokenInvalidSignatureException)
        {
            return (false, null, "Invalid token signature.");
        }
        catch (SecurityTokenInvalidIssuerException)
        {
            return (false, null, "Invalid token issuer.");
        }
        catch (SecurityTokenInvalidAudienceException)
        {
            return (false, null, "Invalid token audience.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Token validation error");
            return (false, null, "Token validation failed.");
        }
    }

    private async Task WriteUnauthorizedResponse(HttpContext context, string message, string? requestId)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/json";

        var response = new
        {
            error = message,
            statusCode = 401,
            timestamp = DateTime.UtcNow,
            requestId,
            path = $"{context.Request.Method} {context.Request.Path}"
        };

        await context.Response.WriteAsJsonAsync(response);
    }
}
