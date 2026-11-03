namespace FieldService.Application.Exceptions;

// Will become 404. Also what a user gets when asking for another company's record,
// because the tenant filter hides it.
public class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message) { }

    public NotFoundException(string entityName, object key)
        : base($"{entityName} with id '{key}' was not found.") { }
}
