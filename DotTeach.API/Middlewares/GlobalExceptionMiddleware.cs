using System.Text.Json;
using DotTeach.Application.Common.Models;
using DotTeach.Domain.Exceptions;

namespace DotTeach.API.Middlewares;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, message, errors, shouldLogAsError) = MapException(exception);

        if (shouldLogAsError)
        {
            _logger.LogError(exception, "Unhandled exception occurred: {Message}", exception.Message);
        }
        else
        {
            _logger.LogWarning(exception, "Handled exception occurred: {Message}", exception.Message);
        }

        if (_env.IsDevelopment() && errors is null && shouldLogAsError)
        {
            errors = new List<string> { exception.Message };
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        var response = ApiResponse<object>.Fail(message, errors);
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, options));
    }

    private static (int StatusCode, string Message, List<string>? Errors, bool ShouldLogAsError) MapException(Exception exception)
    {
        if (exception is BaseAppException appException)
        {
            return (appException.StatusCode, appException.Message, appException.Errors, false);
        }

        return exception switch
        {
            // Validation / bad request exceptions thrown by application/domain code.
            ArgumentException ex => (
                StatusCodes.Status400BadRequest,
                ex.Message,
                new List<string> { ex.Message },
                false),

            // Authentication failures thrown by application/domain code.
            UnauthorizedAccessException ex => (
                StatusCodes.Status401Unauthorized,
                ex.Message,
                new List<string> { ex.Message },
                false),

            KeyNotFoundException ex => (
                StatusCodes.Status404NotFound,
                ex.Message,
                new List<string> { ex.Message },
                false),

            NotSupportedException ex => (
                StatusCodes.Status400BadRequest,
                ex.Message,
                new List<string> { ex.Message },
                false),

            // Keep unexpected runtime/configuration problems as 500.
            // Example: "Stripe SecretKey is not configured." should be fixed in configuration,
            // not returned as a client-side 400.
            _ => (
                StatusCodes.Status500InternalServerError,
                "An unexpected internal server error occurred.",
                null,
                true)
        };
    }
}
