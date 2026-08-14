using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Verifix.Application.Common;
using Verifix.Infrastructure.Options;

namespace Verifix.API.Extensions;

public static class RateLimitingExtensions
{
    public static IServiceCollection AddVerifixRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<RateLimitingOptions>(configuration.GetSection(RateLimitingOptions.SectionName));
        var options = configuration.GetSection(RateLimitingOptions.SectionName).Get<RateLimitingOptions>()
            ?? new RateLimitingOptions();

        if (!options.Enabled)
        {
            return services;
        }

        services.AddRateLimiter(limiterOptions =>
        {
            limiterOptions.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiterOptions.OnRejected = async (context, _) =>
            {
                context.HttpContext.Response.ContentType = "application/json";
                var response = ApiResponse.Fail("Too many requests. Please try again later.");
                await context.HttpContext.Response.WriteAsync(
                    JsonSerializer.Serialize(response, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    }));
            };

            limiterOptions.AddPolicy("auth", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    GetPartitionKey(httpContext, "auth"),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.AuthPermitLimit,
                        Window = TimeSpan.FromSeconds(options.AuthWindowSeconds),
                        QueueLimit = 0
                    }));

            limiterOptions.AddPolicy("authenticated", httpContext =>
                RateLimitPartition.GetFixedWindowLimiter(
                    GetPartitionKey(httpContext, "user"),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.AuthenticatedPermitLimit,
                        Window = TimeSpan.FromSeconds(options.AuthenticatedWindowSeconds),
                        QueueLimit = 0
                    }));

            limiterOptions.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
            {
                if (httpContext.User.Identity?.IsAuthenticated == true)
                {
                    return RateLimitPartition.GetFixedWindowLimiter(
                        GetPartitionKey(httpContext, "user"),
                        _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = options.AuthenticatedPermitLimit,
                            Window = TimeSpan.FromSeconds(options.AuthenticatedWindowSeconds),
                            QueueLimit = 0
                        });
                }

                return RateLimitPartition.GetFixedWindowLimiter(
                    GetPartitionKey(httpContext, "ip"),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = options.GlobalPermitLimit,
                        Window = TimeSpan.FromSeconds(options.GlobalWindowSeconds),
                        QueueLimit = 0
                    });
            });
        });

        return services;
    }

    private static string GetPartitionKey(HttpContext context, string prefix)
    {
        if (prefix == "user")
        {
            var userId = context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrWhiteSpace(userId))
            {
                return $"{prefix}:{userId}";
            }
        }

        return $"{prefix}:{context.Connection.RemoteIpAddress}";
    }
}
