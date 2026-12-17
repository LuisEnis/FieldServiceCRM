namespace FieldService.Domain.Enums;

public enum PlanType { Solo = 1, Team = 2 }

public enum ServiceTaskStatus { New = 1, InProgress = 2, Done = 3, Archived = 4 }

public enum TaskPriority { Low = 1, Medium = 2, High = 3, Urgent = 4 }

public enum ServiceCategory
{
    Installation = 1,
    Maintenance = 2,
    Repair = 3,
    Cleaning = 4,
    Inspection = 5,
    Other = 6,
    Production = 7   // work done in the company's own workshop or factory: no customer visit
}