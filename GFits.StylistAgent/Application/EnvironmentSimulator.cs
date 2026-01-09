using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Domain;
using Microsoft.Extensions.Logging;

namespace GFits.StylistAgent.Application;

/// <summary>
/// Simulates the external environment for the GFits agent.
/// This service acts as the 'Sense' source by populating the environment with stimuli (UserProfiles and OutfitRequests).
/// </summary>
public sealed class EnvironmentSimulator
{
    private readonly IUserProfileRepository _userProfiles;
    private readonly QueueService _queueService;
    private readonly ILogger<EnvironmentSimulator> _logger;
    private readonly Random _random = new();

    public EnvironmentSimulator(
        IUserProfileRepository userProfiles,
        QueueService queueService,
        ILogger<EnvironmentSimulator> logger)
    {
        _userProfiles = userProfiles ?? throw new ArgumentNullException(nameof(userProfiles));
        _queueService = queueService ?? throw new ArgumentNullException(nameof(queueService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Generates requests to maintain environmental stimuli for the agent.
    /// This represents the 'World Change' in the Sense-Think-Act loop.
    /// </summary>
    public async Task GenerateOutfitRequestsAsync(CancellationToken cancellationToken = default)
    {
        // 1. Ensure we have users to generate requests for
        var users = await EnsureUsersExistAsync(5, cancellationToken);
        
        // 2. Generate a random request for one of the users
        var user = users[_random.Next(users.Count)];
        
        _logger.LogInformation("Agent Environment [SENSE]: Generating new OutfitRequest stimuli for user {UserId}.", user.UserId);
        
        var request = new OutfitRequest(
            Guid.NewGuid(),
            user.UserId,
            new BodyMeasurements(
                user.BodyMeasurements.HeightCm + (_random.NextDouble() * 2 - 1), // Slight variance
                user.BodyMeasurements.BustCm,
                user.BodyMeasurements.WaistCm,
                user.BodyMeasurements.HipsCm),
            GetRandomPreferences(),
            DateTimeOffset.UtcNow
        );

        await _queueService.EnqueueAsync(request, cancellationToken);
    }

    private async Task<IReadOnlyList<UserProfile>> EnsureUsersExistAsync(int count, CancellationToken cancellationToken)
    {
        var users = new List<UserProfile>();
        for (int i = 1; i <= count; i++)
        {
            var userId = Guid.Parse($"00000000-0000-0000-0000-{i:D12}");
            var user = await _userProfiles.GetByIdAsync(userId, cancellationToken);
            
            if (user == null)
            {
                _logger.LogInformation("Agent Environment: Creating sample UserProfile {UserId}.", userId);
                user = new UserProfile(
                    userId,
                    new BodyMeasurements(160 + _random.Next(30), 85 + _random.Next(20), 65 + _random.Next(20), 85 + _random.Next(20)),
                    new[] { new Color(GetRandomColor()) },
                    new[] { new StyleTag(GetRandomStyle()) }
                );
                await _userProfiles.SaveAsync(user, cancellationToken);
            }
            users.Add(user);
        }
        return users;
    }

    private string GetRandomColor() => new[] { "Black", "White", "Navy", "Red", "Beige", "Green" }[_random.Next(6)];
    private string GetRandomStyle() => new[] { "Casual", "Formal", "Minimalist", "Edgy", "Chic" }[_random.Next(5)];

    private string GetRandomPreferences()
    {
        var occasions = new[] { "Work meeting", "Dinner date", "Weekend brunch", "Gym session", "Wedding guest" };
        return $"Suggest something for a {occasions[_random.Next(occasions.Length)]}.";
    }
}
