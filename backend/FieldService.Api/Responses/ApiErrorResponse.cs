namespace FieldService.Api.Responses;

// The one shape every error takes, so the frontend can handle them all the same way.
public class ApiErrorResponse
{
    public int Status { get; set; }
    public string Message { get; set; } = string.Empty;

    // Only filled for validation errors: { "name": ["Name is required."] }
    public IDictionary<string, string[]>? Errors { get; set; }

    // Lets you find the matching log entry when a client reports a problem.
    public string? TraceId { get; set; }
}