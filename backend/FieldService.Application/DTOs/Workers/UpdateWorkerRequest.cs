using System.ComponentModel.DataAnnotations;

namespace FieldService.Application.DTOs.Workers;

// The email can't be changed for now. Leave the role out to keep the current one.
public class UpdateWorkerRequest
{
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [EnumDataType(typeof(TeamRole))]
    public TeamRole? Role { get; set; }
}