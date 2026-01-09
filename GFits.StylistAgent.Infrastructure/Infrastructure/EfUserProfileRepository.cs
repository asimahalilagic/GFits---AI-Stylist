using System;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;

namespace GFits.StylistAgent.Infrastructure;

/// <summary>
/// EF Core-based user profile repository.
/// </summary>
public sealed class EfUserProfileRepository : IUserProfileRepository
{
    private readonly GFitsDbContext _dbContext;

    public EfUserProfileRepository(GFitsDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public Task<UserProfile?> GetByIdAsync(Guid userId, CancellationToken cancellationToken = default) =>
        _dbContext.UserProfiles.SingleOrDefaultAsync(p => p.UserId == userId, cancellationToken)!;

    public async Task SaveAsync(UserProfile userProfile, CancellationToken cancellationToken = default)
    {
        if (userProfile is null) throw new ArgumentNullException(nameof(userProfile));
        var existing = await _dbContext.UserProfiles.FindAsync(new object[] { userProfile.UserId }, cancellationToken);
        if (existing is null)
        {
            _dbContext.UserProfiles.Add(userProfile);
        }
        else
        {
            _dbContext.Entry(existing).CurrentValues.SetValues(userProfile);
        }
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}



