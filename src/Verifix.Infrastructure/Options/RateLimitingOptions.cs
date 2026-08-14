namespace Verifix.Infrastructure.Options;

public class RateLimitingOptions
{
    public const string SectionName = "RateLimiting";

    public bool Enabled { get; set; } = true;
    public int GlobalPermitLimit { get; set; } = 100;
    public int GlobalWindowSeconds { get; set; } = 60;
    public int AuthPermitLimit { get; set; } = 20;
    public int AuthWindowSeconds { get; set; } = 60;
    public int AuthenticatedPermitLimit { get; set; } = 300;
    public int AuthenticatedWindowSeconds { get; set; } = 60;
}
