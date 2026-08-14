namespace Verifix.Infrastructure.Options;

public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "Verifix.API";
    public string Audience { get; set; } = "Verifix.Clients";
    public int AccessTokenExpirationMinutes { get; set; } = 60;
}
