namespace FieldService.Application.Exceptions;

// 400 with a list of field errors: { "Name": ["Name is required."] }
public class ValidationFailedException : AppException
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationFailedException(IDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }
}