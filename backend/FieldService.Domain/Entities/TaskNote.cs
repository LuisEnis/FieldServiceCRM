using FieldService.Domain.Common;

namespace FieldService.Domain.Entities;

public class TaskNote : TenantEntity
{
    public int TaskId { get; set; }
    public ServiceTask Task { get; set; } = null!;

    public int AuthorId { get; set; }
    public string Text { get; set; } = string.Empty;
}