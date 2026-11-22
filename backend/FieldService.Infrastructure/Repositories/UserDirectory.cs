using FieldService.Application.Interfaces.Repositories;
using FieldService.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FieldService.Infrastructure.Repositories;

public class UserDirectory : IUserDirectory
{
    private readonly AppDbContext _db;

    public UserDirectory(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyDictionary<int, string>> GetFullNamesAsync(
        int companyId, IEnumerable<int> userIds, CancellationToken cancellationToken = default)
    {
        var ids = userIds.Distinct().ToList();

        if (ids.Count == 0)
        {
            return new Dictionary<int, string>();
        }

        // One query for every id at once. Users have no automatic tenant filter, so the company is checked here.
        return await _db.Users
            .AsNoTracking()
            .Where(u => u.CompanyId == companyId && ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, cancellationToken);
    }
}