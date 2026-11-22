namespace FieldService.Application.Interfaces.Repositories;

// Read-only lookup for showing names. Tasks and notes refer to users by id only,
// because the user entity lives in Infrastructure and Application can't see it.
public interface IUserDirectory
{
    // Only users of the given company are returned; unknown ids are simply missing from the result.
    Task<IReadOnlyDictionary<int, string>> GetFullNamesAsync(
        int companyId, IEnumerable<int> userIds, CancellationToken cancellationToken = default);
}