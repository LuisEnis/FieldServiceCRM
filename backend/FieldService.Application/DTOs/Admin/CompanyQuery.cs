using FieldService.Application.Common;
using FieldService.Domain.Enums;

namespace FieldService.Application.DTOs.Admin;

// Inherits Page, PageSize, SortBy, SortDirection and Search (the company name) from PagedQuery.
public class CompanyQuery : PagedQuery
{
    public CompanyStatusFilter Status { get; set; } = CompanyStatusFilter.All;
    public PlanType? Plan { get; set; }
}