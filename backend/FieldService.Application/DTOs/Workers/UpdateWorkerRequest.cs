using System.ComponentModel.DataAnnotations;

namespace FieldService.Application.DTOs.Workers;

// Only the name can be edited for now. Changing a login email is a bigger decision we can add later.
public class UpdateWorkerRequest
{
    [Required, MaxLength(150)]
    public string FullName { get; set; } = string.Empty;
}