namespace FieldService.Application.Exceptions;

// 401: wrong email or password.
public class UnauthorizedException : AppException
{
    public UnauthorizedException(string message) : base(message) { }
}
