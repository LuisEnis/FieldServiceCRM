namespace FieldService.Domain.Common;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Manager = "Manager";
    public const string Coordinator = "Coordinator";
    public const string Worker = "Worker";

    // For [Authorize(Roles = ...)]: the people who run the company's customers, tasks and dashboards.
    public const string ManagerOrCoordinator = Manager + "," + Coordinator;
}