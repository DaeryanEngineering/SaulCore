using LibVLCSharp.WinForms;

namespace SaulTTS.Ai;

/// <summary>
/// AI Mode orchestrator - manages state machine, threads, and components.
/// </summary>
public sealed class AiModeService : IDisposable
{
    private readonly VideoService _video;
    private readonly TtsHandler _ttsHandler;
    private readonly LmHandler _lmHandler;
    private readonly InterruptService _interrupt;
    private readonly AiStateManager _state;
    private bool _disposed;

    public event Action<AiState>? OnStateChanged;

    public AiModeService()
    {
        var tts = new TtsService();
        var audio = new AudioStreamingService();
        var lm = new LMService();

        _video = new VideoService();
        _interrupt = new InterruptService();
        _state = new AiStateManager();
        _ttsHandler = new TtsHandler(tts, audio);
        _lmHandler = new LmHandler(lm, tts, audio, _state);
    }

    public AiModeService(VideoView videoView) : this()
    {
        _video.Connect(videoView);
    }

    public void Initialize(TextBox inputBox)
    {
        _interrupt.OnInterruptDetected += HandleInterrupt;
        _interrupt.StartMonitoring(inputBox);
        _state.OnStateChanged += state => OnStateChanged?.Invoke(state);

        _video.Play(AiState.Idle);
        PlayReady();
    }

    private void PlayReady()
    {
        var text = _ttsHandler.PrepareTextWithName("I'm ready.");
        _ttsHandler.Speak(text);
    }

    public async Task ProcessInputAsync(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        _interrupt.Reset();

        _state.SetState(AiState.Think, _video.Play);

        var ack = _ttsHandler.PrepareTextWithName("Let me check that...");
        _ttsHandler.Speak(ack);

        try
        {
            var cts = new CancellationTokenSource();
            var response = await _lmHandler.RequestWithTimeoutAsync(message, cts.Token);

            if (!cts.Token.IsCancellationRequested)
            {
                _state.SetState(AiState.Talk, _video.Play);
                var spoken = _ttsHandler.PrepareTextWithName(response);
                await _ttsHandler.SpeakAndWaitAsync(spoken);
            }
        }
        catch (OperationCanceledException)
        {
            _state.SetState(AiState.Listen, _video.Play);
        }
        catch (Exception)
        {
            _state.SetState(AiState.Talk, _video.Play);
            var fail = _ttsHandler.PrepareTextWithName(
                "Hmm... I didn't find anything. Want me to try again?");
            _ttsHandler.Speak(fail);
        }
        finally
        {
            _state.SetState(AiState.Idle, _video.Play);
        }
    }

    private void HandleInterrupt()
    {
        _lmHandler.Cancel();
        _ttsHandler.Stop();
        _state.SetState(AiState.Listen, _video.Play);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _interrupt.OnInterruptDetected -= HandleInterrupt;
        _interrupt.Dispose();
        _ttsHandler.Dispose();
        _lmHandler.Dispose();
        _video.Dispose();
        _disposed = true;
    }
}