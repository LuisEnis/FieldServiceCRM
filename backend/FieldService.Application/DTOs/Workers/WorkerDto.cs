namespace FieldService.Application.DTOs.Workers;

public class WorkerDto
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public TeamRole Role { get; set; }
}