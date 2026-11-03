namespace FieldService.Application.Exceptions;

// Base type: lets the middleware tell "our" expected errors apart from real crashes.
public abstract class AppException : Exception
{
    protected AppException(string message) : base(message) { }
}
