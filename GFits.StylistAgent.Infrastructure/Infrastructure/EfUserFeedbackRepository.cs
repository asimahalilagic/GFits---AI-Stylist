using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.EntityFrameworkCore;

namespace GFits.StylistAgent.Infrastructure;

public sealed class EfUserFeedbackRepository : IUserFeedbackRepository
{
    private readonly GFitsDbContext _dbContext;

    public EfUserFeedbackRepository(GFitsDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task SaveAsync(UserFeedback feedback, CancellationToken cancellationToken = default)
    {
        if (feedback is null) throw new ArgumentNullException(nameof(feedback));

        await _dbContext.UserFeedbacks.AddAsync(feedback, cancellationToken).ConfigureAwait(false);
        await _dbContext.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyCollection<UserFeedback>> GetByRecommendationIdAsync(
        Guid recommendationId,
        CancellationToken cancellationToken = default)
    {
        var feedbacks = await _dbContext.UserFeedbacks
            .Where(f => f.OutfitRecommendationId == recommendationId)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return feedbacks;
    }

    public async Task<IReadOnlyCollection<UserFeedback>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var feedbacks = await _dbContext.UserFeedbacks
            .Where(f => f.UserId == userId)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return feedbacks;
    }

    public async Task<IReadOnlyCollection<UserFeedback>> GetAllAsync(
        CancellationToken cancellationToken = default)
    {
        var feedbacks = await _dbContext.UserFeedbacks
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return feedbacks;
    }
}

