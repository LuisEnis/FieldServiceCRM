namespace FieldService.Application.DTOs.Admin;

public enum CompanyStatus
{
    Active = 1,     // switched on, and the end date (if any) is still ahead
    Expired = 2,    // switched on, but the end date has passed
    Disabled = 3    // switched off by the admin; wins over Expired
}