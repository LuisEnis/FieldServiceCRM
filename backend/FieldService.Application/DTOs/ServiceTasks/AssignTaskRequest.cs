namespace FieldService.Application.DTOs.ServiceTasks;

public class AssignTaskRequest
{
    // The worker's id, or null to leave the task unassigned.
    public int? WorkerId { get; set; }
}