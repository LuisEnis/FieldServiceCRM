namespace FieldService.Application.Exceptions;

// 409: duplicate email, plan limit reached, and similar.
public class ConflictException : AppException
{
    public ConflictException(string message) : base(message) { }
}
