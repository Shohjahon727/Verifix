namespace Verifix.Application.DTOs.Platform;

public record PlatformStatusDto(
    string ApiVersion,
    bool RateLimitingEnabled,
    bool RedisConnected,
    bool BackgroundJobsEnabled,
    int PendingJobs,
    int RunningJobs,
    DateTime ServerTimeUtc);
