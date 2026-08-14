namespace Verifix.Application.DTOs.Jobs;

public record EnqueueJobRequest(
    string JobType,
    DateOnly? From = null,
    DateOnly? To = null,
    int? Year = null,
    int? Month = null,
    DateTime? ScheduledAt = null);

public record JobQuery(
    string? JobType = null,
    string? Status = null,
    int Page = 1,
    int PageSize = 20);

public record BackgroundJobDto(
    Guid Id,
    string JobType,
    string Status,
    string? PayloadJson,
    string? ResultJson,
    string? ErrorMessage,
    DateTime? ScheduledAt,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    bool IsRecurring,
    DateTime CreatedAt);

public record JobScheduleDto(
    string JobType,
    string CronExpression,
    bool IsEnabled,
    DateTime? LastRunAt,
    DateTime? NextRunAt);
