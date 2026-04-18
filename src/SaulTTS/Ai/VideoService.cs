using LibVLCSharp.Shared;
using LibVLCSharp.WinForms;

namespace SaulTTS.Ai;

/// <summary>
/// Video playback service for Saul animations using LibVLCSharp.
/// </summary>
public sealed class VideoService : IDisposable
{
    private LibVLC? _libVlc;
    private MediaPlayer? _player;
    private bool _disposed;

    public VideoService()
    {
        Core.Initialize();
        _libVlc = new LibVLC();
        _player = new MediaPlayer(_libVlc);
    }

    public void Connect(VideoView view)
    {
        view.MediaPlayer = _player;
    }

    public MediaPlayer? Player => _player;

    public AiState CurrentState { get; private set; } = AiState.Idle;

    public void Play(AiState state)
    {
        if (_player is null) return;

        var videoPath = GetVideoPath(state);
        if (!File.Exists(videoPath)) return;

        if (_player.IsPlaying)
        {
            _player.Stop();
        }

        using var media = new Media(_libVlc!, videoPath, FromType.FromPath);
        _player.Play(media);
        CurrentState = state;
    }

    public void Stop()
    {
        if (_player is null) return;
        _player.Stop();
        CurrentState = AiState.Idle;
    }

    public void Pause()
    {
        if (_player is null || !_player.IsPlaying) return;
        _player.Pause();
    }

    public void Resume()
    {
        if (_player is null || !_player.IsPlaying) return;
        _player.SetPause(false);
    }

    private static string GetVideoPath(AiState state)
    {
        var basePath = Settings.Ai.VideoDirectory;
        var fileName = state switch
        {
            AiState.Idle => Settings.Ai.VideoIdle,
            AiState.Listen => Settings.Ai.VideoListen,
            AiState.Think => Settings.Ai.VideoThink,
            AiState.Talk => Settings.Ai.VideoTalk,
            _ => Settings.Ai.VideoIdle
        };
        return Path.Combine(basePath, fileName);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _player?.Dispose();
        _libVlc?.Dispose();
        _disposed = true;
    }
}