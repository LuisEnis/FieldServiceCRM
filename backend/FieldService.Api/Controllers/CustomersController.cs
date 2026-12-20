using FieldService.Application.Common;
using FieldService.Application.DTOs.Customers;
using FieldService.Application.Interfaces.Services;
using FieldService.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FieldService.Api.Controllers;

[ApiController]
[Route("api/customers")]
[Authorize(Roles = Roles.ManagerOrCoordinator)]   // every endpoint below is Manager-only
public class CustomersController : ControllerBase
{
    private readonly ICustomerService _customers;

    public CustomersController(ICustomerService customers)
    {
        _customers = customers;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<CustomerDto>>> GetPaged(
        [FromQuery] CustomerQuery query, CancellationToken cancellationToken)
    {
        return Ok(await _customers.GetPagedAsync(query, cancellationToken));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CustomerDto>> GetById(int id, CancellationToken cancellationToken)
    {
        return Ok(await _customers.GetByIdAsync(id, cancellationToken));
    }

    [HttpPost]
    public async Task<ActionResult<CustomerDto>> Create(
        CreateCustomerRequest request, CancellationToken cancellationToken)
    {
        var customer = await _customers.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = customer.Id }, customer);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CustomerDto>> Update(
        int id, UpdateCustomerRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _customers.UpdateAsync(id, request, cancellationToken));
    }

    [HttpPost("{id:int}/archive")]
    public async Task<IActionResult> Archive(int id, CancellationToken cancellationToken)
    {
        await _customers.ArchiveAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:int}/restore")]
    public async Task<IActionResult> Restore(int id, CancellationToken cancellationToken)
    {
        await _customers.RestoreAsync(id, cancellationToken);
        return NoContent();
    }
}