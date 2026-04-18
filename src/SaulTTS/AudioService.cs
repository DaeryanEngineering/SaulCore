using System.Media;

namespace SaulTTS;

/// <summary>
/// Audio playback service for cached phrase audio files.
/// </summary>
public sealed class AudioService : IDisposable
{
    private readonly Dictionary<string, SoundPlayer> _players = new();
    private bool _disposed;

    /// <summary>
    /// Load all WAV files from the cache directory as playable phrases.
    /// </summary>
    public void LoadCache()
    {
        var cacheDir = Settings.Audio.CacheDirectory;
        if (!Directory.Exists(cacheDir)) return;

        foreach (var file in Directory.GetFiles(cacheDir, "*.wav"))
        {
            var key = Path.GetFileNameWithoutExtension(file);
            _players[key] = new SoundPlayer(file);
        }
    }

    /// <summary>
    /// Play a cached phrase asynchronously (non-blocking).
    /// </summary>
    public void Play(string phraseKey)
    {
        if (_players.TryGetValue(phraseKey, out var player))
        {
            player.Play();
        }
    }

    /// <summary>
    /// Play a cached phrase synchronously (blocks until complete).
    /// </summary>
    public void PlayBlocking(string phraseKey)
    {
        if (_players.TryGetValue(phraseKey, out var player))
        {
            player.PlaySync();
        }
    }

    /// <summary>
    /// Check if a phrase exists in the cache.
    /// </summary>
    public bool HasPhrase(string phraseKey) => _players.ContainsKey(phraseKey);

    public void Dispose()
    {
        if (_disposed) return;
        foreach (var player in _players.Values)
        {
            player.Dispose();
        }
        _players.Clear();
        _disposed = true;
    }
}