namespace FieldService.Application.DTOs.Admin;

public enum CompanyStatusFilter
{
    All = 1,
    Active = 2,
    ExpiringSoon = 3,   // Active, with an end date within the next 14 days
    Expired = 4,
    Disabled = 5
}