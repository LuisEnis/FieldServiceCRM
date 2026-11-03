namespace FieldService.Application.Exceptions;

// 403: logged in, but not allowed to do this (for example a worker editing a task that isn't theirs).
public class ForbiddenException : AppException
{
    public ForbiddenException(string message) : base(message) { }
}
