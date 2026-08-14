namespace Verifix.Infrastructure.Options;

public class CacheOptions
{
    public const string SectionName = "Cache";

    public string? RedisConnectionString { get; set; }
    public int DefaultExpirationMinutes { get; set; } = 5;
    public int DashboardExpirationMinutes { get; set; } = 5;
    public int ComplianceSummaryExpirationMinutes { get; set; } = 5;
}
