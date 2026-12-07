using System.Diagnostics;
using System.Net;
using Clinora.Business.AI.Contracts;
using Clinora.Business.AI.Providers;
using Clinora.Entities.Enums;
using Microsoft.Extensions.Logging;

namespace Clinora.Business.AI.Pipeline;

/// <summary>Tries the providers in order. The offline provider is last and does not fail.</summary>
internal sealed partial class AiFallbackChain
{
    private static readonly TimeSpan DefaultPause = TimeSpan.FromSeconds(60);

    private readonly IReadOnlyList<IClinicalAiProvider> _providers;
    private readonly ProviderHealthTracker _health;
    private readonly ILogger<AiFallbackChain> _logger;

    public AiFallbackChain(
        IEnumerable<IClinicalAiProvider> providers, ProviderHealthTracker health, ILogger<AiFallbackChain> logger)
    {
        // Registration order does not matter; the tier order is the enum order.
        _providers = providers.OrderBy(p => p.Kind).ToList();
        _health = health;
        _logger = logger;
    }

    /// <summary>The tier that would be tried first right now.</summary>
    public AiProviderKind PreferredProvider
        => _providers.First(p => p.IsConfigured && !_health.IsBlocked(p.Kind)).Kind;

    public async Task<AiResponse<T>> ExecuteAsync<T>(
        Func<IClinicalAiProvider, CancellationToken, Task<T>> operation, CancellationToken cancellationToken)
    {
        var trail = new List<string>();
        var stopwatch = Stopwatch.StartNew();

        foreach (var provider in _providers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!provider.IsConfigured)
            {
                trail.Add($"{provider.Kind}: API anahtarı tanımlı değil");
                continue;
            }

            if (_health.IsBlocked(provider.Kind))
            {
                trail.Add($"{provider.Kind}: sınır veya yoğunluk nedeniyle beklemede");
                continue;
            }

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(provider.Timeout);

            try
            {
                var result = await operation(provider, timeout.Token);
                return new AiResponse<T>(
                    result, provider.Kind, provider.ModelId, provider.Kind == AiProviderKind.Offline,
                    (int)stopwatch.ElapsedMilliseconds, trail);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                // Otherwise every following click would wait for the same silent service again.
                _health.Block(provider.Kind, DefaultPause);
                Skip(provider, "zaman aşımı", trail);
            }
            catch (AiProviderException exception)
            {
                // Rate limited or overloaded: not worth asking again right away.
                if (exception.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
                {
                    _health.Block(provider.Kind, exception.RetryAfter ?? DefaultPause);
                }

                Skip(provider, exception.Message, trail);
            }
            catch (Exception exception) when (exception is HttpRequestException or IOException)
            {
                Skip(provider, "ağ hatası", trail);
            }
            catch (Exception exception) when (exception is not OperationCanceledException
                                                  && provider.Kind != AiProviderKind.Offline)
            {
                // A defect in one tier must not stop a live consultation.
                LogUnexpected(exception, provider.Kind);
                Skip(provider, "beklenmeyen hata", trail);
            }
        }

        throw new AiProviderException("Hiçbir analiz motoru yanıt veremedi.");
    }

    private void Skip(IClinicalAiProvider provider, string reason, List<string> trail)
    {
        trail.Add($"{provider.Kind}: {reason}");
        LogSkipped(provider.Kind, reason);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "AI provider {Provider} skipped: {Reason}")]
    private partial void LogSkipped(AiProviderKind provider, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unexpected failure in AI provider {Provider}")]
    private partial void LogUnexpected(Exception exception, AiProviderKind provider);
}
