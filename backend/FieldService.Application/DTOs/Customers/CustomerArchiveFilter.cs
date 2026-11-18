namespace FieldService.Application.DTOs.Customers;

public enum CustomerArchiveFilter
{
    Active = 1,     // default: archived customers are hidden
    Archived = 2,
    All = 3
}