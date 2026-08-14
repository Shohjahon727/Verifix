namespace Verifix.Infrastructure.Options;

public class BackgroundJobOptions
{
    public const string SectionName = "BackgroundJobs";

    public bool Enabled { get; set; } = true;
    public int PollIntervalSeconds { get; set; } = 30;
    public int MaxConcurrentJobs { get; set; } = 2;

    public JobScheduleOptions PayrollCalculate { get; set; } = new()
    {
        CronExpression = "0 9 1 * *",
        Enabled = true
    };

    public JobScheduleOptions AiScan { get; set; } = new()
    {
        CronExpression = "0 8 * * 1",
        Enabled = true
    };

    public JobScheduleOptions ComplianceAudit { get; set; } = new()
    {
        CronExpression = "0 8 * * 1",
        Enabled = true
    };
}

public class JobScheduleOptions
{
    public bool Enabled { get; set; } = true;
    public string CronExpression { get; set; } = "0 8 * * 1";
}
