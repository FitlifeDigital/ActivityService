using Activity.Api.Domain;
using Microsoft.AspNetCore.Mvc;

namespace Activity.Api.Controllers;

[ApiController]
public class ActivitiesController : ControllerBase
{
    private readonly IActivityRepository _repository;
    private readonly InactivityPolicy _policy;
    private readonly IInactivityEventPublisher? _eventPublisher;

    // Får repository, inaktivitetsregel og RabbitMQ-publisher ind via Dependency Injection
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
        // Validerer input og returnerer 400 Bad Request ved ugyldige data
        if (request.MemberId == Guid.Empty)
            return BadRequest("MemberId skal være et gyldigt GUID.");

        if (string.IsNullOrWhiteSpace(request.ActivityType))
            return BadRequest("ActivityType mangler.");

        // Bruger nuværende tidspunkt, hvis der ikke er sendt en dato med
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
        // Henter sidste aktivitet og beregner om medlemmet er inaktivt (14+ dage)
        var lastActivity = _repository.GetLastActivity(id);
        var isInactive = _policy.IsInactive(lastActivity, DateTime.UtcNow);
        var daysSince = _policy.DaysSinceLastActivity(lastActivity, DateTime.UtcNow);

        // Hvis medlemmet er inaktivt (og har trænet før), sendes event asynkront til RabbitMQ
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
}

public record RegisterActivityRequest(
    Guid MemberId,
    string? ActivityType,
    DateTime? OccurredAtUtc = null
);