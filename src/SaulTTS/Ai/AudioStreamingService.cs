using NAudio.Wave;

namespace SaulTTS.Ai;

/// <summary>
/// Streaming audio playback service for in-memory PCM data.
/// Uses NAudio for real-time playback.
/// </summary>
public sealed class AudioStreamingService : IDisposable
{
    private WaveOutEvent? _waveOut;
    private BufferedWaveProvider? _buffer;
    private bool _disposed;
    private bool _isPlaying;

    public bool IsPlaying => _isPlaying;

    public void Play(float[] samples, int sampleRate)
    {
        Stop();

        var waveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1);
        var buffer = new BufferedWaveProvider(waveFormat)
        {
            BufferLength = samples.Length * 4
        };

        var byteData = new byte[samples.Length * 4];
        Buffer.BlockCopy(samples, 0, byteData, 0, byteData.Length);
        buffer.AddSamples(byteData, 0, byteData.Length);

        _waveOut = new WaveOutEvent();
        _waveOut.Init(buffer);
        _waveOut.PlaybackStopped += OnPlaybackStopped;
        _waveOut.Play();
        _buffer = buffer;
        _isPlaying = true;
    }

    public void Stop()
    {
        if (_waveOut is null) return;

        _waveOut.Stop();
        _waveOut.Dispose();
        _waveOut = null;
        _buffer = null;
        _isPlaying = false;
    }

    private void OnPlaybackStopped(object? sender, StoppedEventArgs e)
    {
        _isPlaying = false;
    }

    public void Dispose()
    {
        if (_disposed) return;
        Stop();
        _disposed = true;
    }
}