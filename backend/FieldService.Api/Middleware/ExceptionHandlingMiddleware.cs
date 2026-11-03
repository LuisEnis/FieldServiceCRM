using System.Text.Json;
using FieldService.Api.Responses;
using FieldService.Application.Exceptions;

namespace FieldService.Api.Middleware;

public class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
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

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        // The client disconnected: nobody is waiting for a response, and it isn't an error.
        if (ex is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
        {
            return;
        }

        // Too late to change the response if it has already started streaming.
        if (context.Response.HasStarted)
        {
            _logger.LogError(ex, "Exception after the response had started.");
            return;
        }

        (int Status, string Message, IDictionary<string, string[]>? Errors) result = ex switch
        {
            ValidationFailedException v => (StatusCodes.Status400BadRequest, v.Message, v.Errors),
            BusinessRuleException => (StatusCodes.Status400BadRequest, ex.Message, null),
            UnauthorizedException => (StatusCodes.Status401Unauthorized, ex.Message, null),
            ForbiddenException => (StatusCodes.Status403Forbidden, ex.Message, null),
            NotFoundException => (StatusCodes.Status404NotFound, ex.Message, null),
            ConflictException => (StatusCodes.Status409Conflict, ex.Message, null),

            // Anything else is a real bug: never leak its details to the client.
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred.", null)
        };

        if (ex is AppException)
        {
            _logger.LogWarning("Handled {ExceptionType}: {Message}", ex.GetType().Name, ex.Message);
        }
        else
        {
            _logger.LogError(ex, "Unhandled exception.");
        }

        var response = new ApiErrorResponse
        {
            Status = result.Status,
            Message = result.Message,
            Errors = result.Errors,
            TraceId = context.TraceIdentifier
        };

        context.Response.Clear();
        context.Response.StatusCode = result.Status;
        context.Response.ContentType = "application/json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}