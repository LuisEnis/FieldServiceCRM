using System.ComponentModel.DataAnnotations;

namespace FieldService.Application.DTOs.Customers;

// Same fields as creating: the id comes from the URL, not the body.
public class UpdateCustomerRequest
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [EmailAddress, MaxLength(200)]
    public string? Email { get; set; }

    [Required, MaxLength(50)]
    public string Phone { get; set; } = string.Empty;

    [Required, MaxLength(300)]
    public string Address { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? City { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }
}