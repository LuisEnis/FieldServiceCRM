using System.ComponentModel.DataAnnotations;

namespace FieldService.Application.DTOs.Workers;

public class CreateWorkerRequest
{
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8), MaxLength(100)]
    public string Password { get; set; } = string.Empty;

    [EnumDataType(typeof(TeamRole))]
    public TeamRole Role { get; set; } = TeamRole.Worker;
}