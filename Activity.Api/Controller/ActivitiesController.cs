using Activity.Api.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Activity.Api.Controllers;

[ApiController]
public class ActivitiesController : ControllerBase
{
    private readonly IActivityRepository _repository;
    private readonly InactivityPolicy _policy;

    public ActivitiesController(IActivityRepository repository, InactivityPolicy policy)
    {
        _repository = repository;
        _policy = policy;
    }

    [HttpPost("activities")]
    public IActionResult RegisterActivity([FromBody] RegisterActivityRequest request)
    {
        if (request.MemberId == Guid.Empty)
            return BadRequest("MemberId skal være et gyldigt GUID.");

        // NYT: Afviser tom ActivityType med 400 Bad Request til fejltest i Postman
        if (string.IsNullOrWhiteSpace(request.ActivityType))
            return BadRequest("ActivityType mangler.");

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
    public IActionResult GetMemberStatus(Guid id)
    {
        var lastActivity = _repository.GetLastActivity(id);
        var isInactive = _policy.IsInactive(lastActivity, DateTime.UtcNow);

        return Ok(new
        {
            MemberId = id,
            Status = isInactive ? "Inactive" : "Active",
            // NYT: Bruger vores TDD-metode i API-svaret (returnerer antal dage eller -1)
            DaysSinceLastActivity = _policy.DaysSinceLastActivity(lastActivity, DateTime.UtcNow),
            LastActivityUtc = lastActivity
        });
    }
}

public record RegisterActivityRequest(
    Guid MemberId,
    string? ActivityType, // NYT: '?' tillader null, så vores eget tjek ovenfor fanger det
    DateTime? OccurredAtUtc = null
);