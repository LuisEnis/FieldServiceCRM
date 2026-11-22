namespace FieldService.Application.DTOs.ServiceTasks;

public enum TaskStatusFilter
{
    Active = 1,     // default: everything except archived
    New = 2,
    InProgress = 3,
    Overdue = 4,    // computed: due date passed and the task is New or InProgress
    Done = 5,
    Archived = 6,
    All = 7,
    Open = 8        // work still to do: New or InProgress
}