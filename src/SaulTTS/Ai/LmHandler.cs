using SaulTTS;

namespace SaulTTS.Ai;

/// <summary>
/// Handles LM Studio requests with timeout and retry logic.
/// </summary>
public sealed class LmHandler : IDisposable
{
    private readonly LMService _lm;
    private readonly TtsService _tts;
    private readonly AudioStreamingService _audio;
    private readonly AiStateManager _state;
    private CancellationTokenSource? _cts;
    private bool _disposed;

    public LmHandler(LMService lm, TtsService tts, AudioStreamingService audio, AiStateManager state)
    {
        _lm = lm;
        _tts = tts;
        _audio = audio;
        _state = state;
    }

    public async Task<string> RequestWithTimeoutAsync(string message, CancellationToken externalToken)
    {
        _cts = new CancellationTokenSource();
        var linked = CancellationTokenSource.CreateLinkedTokenSource(externalToken, _cts.Token);
        linked.CancelAfter(Settings.Ai.TimeoutMs);

        try
        {
            return await _lm.SendMessageAsync(message);
        }
        catch (Exception) when (!linked.Token.IsCancellationRequested)
        {
            _state.SetState(AiState.Talk, null);

            var timeoutPhrase = "Still checking, one moment...";
            if (ShouldInsertName())
            {
                timeoutPhrase = $"{Settings.User.Name}, {timeoutPhrase.ToLower()}";
            }

            var audio = _tts.GenerateInMemory(timeoutPhrase);
            _audio.Play(audio, _tts.SampleRate);

            while (_audio.IsPlaying && !linked.Token.IsCancellationRequested)
            {
                try { await Task.Delay(100, linked.Token); }
                catch (OperationCanceledException) { break; }
            }

            if (!linked.Token.IsCancellationRequested)
            {
                return await _lm.SendMessageAsync(message);
            }

            return string.Empty;
        }
    }

    private bool ShouldInsertName()
    {
        return new Random().Next(100) < Settings.User.NameChancePercent;
    }

    public void Cancel() => _cts?.Cancel();

    public void Dispose()
    {
        if (_disposed) return;
        _cts?.Dispose();
        _disposed = true;
    }
}