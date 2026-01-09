using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GFits.StylistAgent.Application;
using GFits.StylistAgent.Domain;
using Microsoft.AspNetCore.Mvc;

namespace GFits.StylistAgent.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class UserProfilesController : ControllerBase
{
    private readonly IUserProfileRepository _userProfileRepository;

    public UserProfilesController(IUserProfileRepository userProfileRepository)
    {
        _userProfileRepository = userProfileRepository ?? throw new ArgumentNullException(nameof(userProfileRepository));
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserProfile>>> GetAll(CancellationToken cancellationToken)
    {
        // For demonstration, we'll return all available profiles.
        // In a real app, this would be paginated or scoped to the current user.
        var profiles = new List<UserProfile>();
        for (int i = 1; i <= 20; i++)
        {
            var userId = Guid.Parse($"00000000-0000-0000-0000-{i:D12}");
            var user = await _userProfileRepository.GetByIdAsync(userId, cancellationToken);
            if (user != null) profiles.Add(user);
        }
        return Ok(profiles);
    }
}
