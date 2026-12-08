using System.ComponentModel.DataAnnotations;

namespace FieldService.Application.DTOs.Auth;

public class SetPasswordRequest
{
    [Required, MinLength(8), MaxLength(100)]
    public string NewPassword { get; set; } = string.Empty;
}