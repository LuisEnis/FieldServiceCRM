namespace FieldService.Application.Exceptions;

// 400: a business rule was broken (for example, completing an archived task).
public class BusinessRuleException : AppException
{
    public BusinessRuleException(string message) : base(message) { }
}
