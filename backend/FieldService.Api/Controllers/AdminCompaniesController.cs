using FieldService.Application.Common;
using FieldService.Application.DTOs.Admin;
using FieldService.Application.DTOs.Auth;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldService.Api.Controllers;

[ApiController]
[Route("api/admin/companies")]
[Authorize(Roles = Roles.Admin)]   // every endpoint below is for the platform admin only
public class AdminCompaniesController : ControllerBase
{
    private readonly IAdminService _admin;

    public AdminCompaniesController(IAdminService admin)
    {
        _admin = admin;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<CompanyDto>>> GetPaged(
        [FromQuery] CompanyQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _admin.GetCompaniesAsync(query, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CompanyDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _admin.GetCompanyAsync(id, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<CompanyDto>> Create(
        CreateCompanyRequest request, CancellationToken cancellationToken)
    {
        var company = await _admin.CreateCompanyAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = company.Id }, company);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CompanyDto>> Update(
        int id, UpdateCompanyRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _admin.UpdateCompanyAsync(id, request, cancellationToken));
    }

    [HttpPut("{id:int}/subscription")]
    public async Task<ActionResult<CompanyDto>> SetSubscription(
        int id, SetSubscriptionRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _admin.SetSubscriptionAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:int}/activate")]
    public async Task<ActionResult<CompanyDto>> Activate(int id, CancellationToken cancellationToken)
    {
        return Ok(await _admin.ActivateAsync(id, cancellationToken));
    }

    [HttpPost("{id:int}/deactivate")]
    public async Task<ActionResult<CompanyDto>> Deactivate(int id, CancellationToken cancellationToken)
    {
        return Ok(await _admin.DeactivateAsync(id, cancellationToken));
    }

    [HttpGet("{id:int}/managers")]
    public async Task<ActionResult<IReadOnlyList<ManagerDto>>> GetManagers(
        int id, CancellationToken cancellationToken)
    {
        return Ok(await _admin.GetManagersAsync(id, cancellationToken));
    }

    [HttpPost("{id:int}/managers/{managerId:int}/reset-password")]
    public async Task<IActionResult> ResetManagerPassword(
        int id, int managerId, SetPasswordRequest request, CancellationToken cancellationToken)
    {
        await _admin.ResetManagerPasswordAsync(id, managerId, request, cancellationToken);
        return NoContent();
    }
}