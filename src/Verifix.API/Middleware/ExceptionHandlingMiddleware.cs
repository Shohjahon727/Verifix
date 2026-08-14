using System.Net;
using System.Text.Json;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Verifix.Application.Common;
using Verifix.Application.Common.Exceptions;

namespace Verifix.API.Middleware;

public class ExceptionHandlingMiddleware(
    RequestDelegate next,
    ILogger<ExceptionHandlingMiddleware> logger,
    IHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message, errors) = exception switch
        {
            ValidationException validation => (
                HttpStatusCode.BadRequest,
                "Validation failed.",
                validation.Errors.Select(e => e.ErrorMessage).ToList() as IReadOnlyList<string>),
            AppException app => (
                (HttpStatusCode)app.StatusCode,
                app.Message,
                (IReadOnlyList<string>?)null),
            DbUpdateException dbUpdate => (
                HttpStatusCode.BadRequest,
                ResolveDatabaseMessage(dbUpdate, environment.IsDevelopment()),
                (IReadOnlyList<string>?)null),
            _ => (
                HttpStatusCode.InternalServerError,
                environment.IsDevelopment()
                    ? exception.Message
                    : "An unexpected error occurred.",
                (IReadOnlyList<string>?)null)
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var response = ApiResponse.Fail(message, errors);
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }

    private static string ResolveDatabaseMessage(DbUpdateException exception, bool isDevelopment)
    {
        var inner = exception.InnerException?.Message ?? exception.Message;

        if (inner.Contains("attendance_logs", StringComparison.OrdinalIgnoreCase) &&
            inner.Contains("does not exist", StringComparison.OrdinalIgnoreCase))
        {
            return "attendance_logs table is missing. Run: dotnet ef database update";
        }

        return isDevelopment ? inner : "Database operation failed.";
    }
}
