using System.Threading.RateLimiting;
using FieldService.Api.Responses;
using Microsoft.AspNetCore.RateLimiting;

namespace FieldService.Api.Security;

public static class RateLimitPolicies
{
    public const string Login = "login";
    public const string Session = "session";
    public const string Password = "password";
}

public static class RateLimiting
{
    public static void Configure(RateLimiterOptions options)
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        // A safety net for the whole API.
        options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => Window(300)));

        // Signing in. Wrong passwords also lock the account itself after a few tries.
        options.AddPolicy(RateLimitPolicies.Login, context =>
            RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => Window(20)));

        // Refreshing and ending a session: every user does it regularly, so the limit is more generous.
        options.AddPolicy(RateLimitPolicies.Session, context =>
            RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => Window(60)));

        // Changing a password.
        options.AddPolicy(RateLimitPolicies.Password, context =>
            RateLimitPartition.GetFixedWindowLimiter(PartitionKey(context), _ => Window(5)));

        // The answer has the same shape as every other error, and says how long to wait.
        options.OnRejected = async (context, cancellationToken) =>
        {
            if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
            {
                context.HttpContext.Response.Headers.RetryAfter =
                    ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
            }

            context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;

            await context.HttpContext.Response.WriteAsJsonAsync(
                new ApiErrorResponse
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Message = "Too many requests. Please wait a moment and try again.",
                    TraceId = context.HttpContext.TraceIdentifier
                },
                cancellationToken);
        };
    }

    // Who is being counted: the signed-in user, or the caller's address when nobody is signed in.
    private static string PartitionKey(HttpContext context)
    {
        var userId = context.User.FindFirst("sub")?.Value;
        return userId is not null ? $"user:{userId}" : $"ip:{context.Connection.RemoteIpAddress}";
    }

    private static FixedWindowRateLimiterOptions Window(int permitsPerMinute) => new()
    {
        PermitLimit = permitsPerMinute,
        Window = TimeSpan.FromMinutes(1),
        QueueLimit = 0   // over the limit means rejected right away, never queued
    };
}