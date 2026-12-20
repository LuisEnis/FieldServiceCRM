namespace FieldService.Application.DTOs.Workers;

// The roles a manager can give to a team member. Managers themselves are created by the platform admin.
public enum TeamRole
{
    Worker = 1,        // does the field work; counts toward the plan's worker limit
    Coordinator = 2    // runs customers and tasks like a manager, but can't manage the team
}