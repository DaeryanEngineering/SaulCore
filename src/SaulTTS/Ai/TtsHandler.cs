using SaulTTS;

namespace SaulTTS.Ai;

/// <summary>
/// Handles TTS generation and audio playback.
/// </summary>
public sealed class TtsHandler : IDisposable
{
    private readonly TtsService _tts;
    private readonly AudioStreamingService _audio;
    private bool _disposed;

    public TtsHandler(TtsService tts, AudioStreamingService audio)
    {
        _tts = tts;
        _audio = audio;
    }

    public int SampleRate => _tts.SampleRate;

    public void Speak(string text)
    {
        var audio = _tts.GenerateInMemory(text);
        _audio.Play(audio, _tts.SampleRate);
    }

    public async Task SpeakAndWaitAsync(string text)
    {
        var audio = _tts.GenerateInMemory(text);
        _audio.Play(audio, _tts.SampleRate);

        while (_audio.IsPlaying)
        {
            await Task.Delay(100);
        }
    }

    public string PrepareTextWithName(string text)
    {
        if (ShouldInsertName())
        {
            return $"{Settings.User.Name}, {text.ToLower()}";
        }
        return text;
    }

    private bool ShouldInsertName()
    {
        return new Random().Next(100) < Settings.User.NameChancePercent;
    }

    public void Stop() => _audio.Stop();

    public void Dispose()
    {
        if (_disposed) return;
        _audio.Dispose();
        _disposed = true;
    }
}