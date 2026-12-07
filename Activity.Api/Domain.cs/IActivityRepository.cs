using System.Collections.Concurrent;

namespace Activity.Api.Domain;

public interface IActivityRepository
{
    void SaveLastActivity(Guid memberId, DateTime occurredAtUtc);
    DateTime? GetLastActivity(Guid memberId);
}

public class InMemoryActivityRepository : IActivityRepository
{
    private readonly ConcurrentDictionary<Guid, DateTime> _store = new();

    public void SaveLastActivity(Guid memberId, DateTime occurredAtUtc)
        => _store[memberId] = occurredAtUtc;

    public DateTime? GetLastActivity(Guid memberId)
        => _store.TryGetValue(memberId, out var last) ? last : null;
}