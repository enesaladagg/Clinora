using System.Collections.Concurrent;
using Clinora.Entities.Enums;

namespace Clinora.Business.AI.Pipeline;

/// <summary>Remembers rate limited providers so they are not called again too early.</summary>
internal sealed class ProviderHealthTracker
{
    private readonly ConcurrentDictionary<AiProviderKind, DateTimeOffset> _blockedUntil = new();
    private readonly TimeProvider _timeProvider;

    public ProviderHealthTracker(TimeProvider timeProvider) => _timeProvider = timeProvider;

    public void Block(AiProviderKind provider, TimeSpan duration)
        => _blockedUntil[provider] = _timeProvider.GetUtcNow() + duration;

    public bool IsBlocked(AiProviderKind provider)
        => _blockedUntil.TryGetValue(provider, out var until) && until > _timeProvider.GetUtcNow();
}
