using System.ComponentModel.DataAnnotations;

namespace FieldService.Application.DTOs.ServiceTasks;

public class AddTaskNoteRequest
{
    [Required, MaxLength(2000)]
    public string Text { get; set; } = string.Empty;
}