using System.Security.Claims;
using Activity.Api.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Activity.Api.Controllers;

[ApiController]
[Authorize]
public class ActivitiesController : ControllerBase
{
    private readonly IActivityRepository _repository;
    private readonly InactivityPolicy _policy;
    private readonly IInactivityEventPublisher? _eventPublisher;

    public ActivitiesController(
        IActivityRepository repository,
        InactivityPolicy policy,
        IInactivityEventPublisher? eventPublisher = null)
    {
        _repository = repository;
        _policy = policy;
        _eventPublisher = eventPublisher;
    }

    [HttpPost("activities")]
    public IActionResult RegisterActivity([FromBody] RegisterActivityRequest request)
    {
        if (request.MemberId == Guid.Empty)
            return BadRequest("MemberId skal være et gyldigt GUID.");

        if (string.IsNullOrWhiteSpace(request.ActivityType))
            return BadRequest("ActivityType mangler.");

        if (!IsService() && !IsOwnMember(request.MemberId))
            return Forbid();

        var timestamp = request.OccurredAtUtc ?? DateTime.UtcNow;
        _repository.SaveLastActivity(request.MemberId, timestamp);

        return Created($"/members/{request.MemberId}/status", new
        {
            request.MemberId,
            request.ActivityType,
            OccurredAtUtc = timestamp
        });
    }

    [HttpGet("members/{id:guid}/status")]
    public async Task<IActionResult> GetMemberStatus(Guid id)
    {
        if (!IsTrainerOrService() && !IsOwnMember(id))
            return Forbid();

        var lastActivity = _repository.GetLastActivity(id);
        var isInactive = _policy.IsInactive(lastActivity, DateTime.UtcNow);
        var daysSince = _policy.DaysSinceLastActivity(lastActivity, DateTime.UtcNow);

        if (isInactive && lastActivity is not null && daysSince > 0 && _eventPublisher is not null)
            await _eventPublisher.PublishMemberInactiveAsync(id, lastActivity.Value, daysSince);

        return Ok(new
        {
            MemberId = id,
            Status = isInactive ? "Inactive" : "Active",
            DaysSinceLastActivity = daysSince,
            LastActivityUtc = lastActivity
        });
    }

    private Guid? GetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return Guid.TryParse(raw, out var id) ? id : null;
    }

    private bool HasRole(string role) =>
        User.Claims.Any(c => (c.Type == ClaimTypes.Role || c.Type == "role") &&
                             c.Value.Equals(role, StringComparison.OrdinalIgnoreCase));

    private bool IsOwnMember(Guid memberId) => HasRole("member") && GetUserId() == memberId;
    private bool IsService() => HasRole("service");
    private bool IsTrainerOrService() => HasRole("trainer") || HasRole("service");
}

public record RegisterActivityRequest(
    Guid MemberId,
    string? ActivityType,
    DateTime? OccurredAtUtc = null
);