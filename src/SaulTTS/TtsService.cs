using SherpaOnnx;

namespace SaulTTS;

/// <summary>
/// TTS service for generating audio from text using PocketTTS voice cloning.
/// </summary>
public sealed class TtsService : IDisposable
{
    private OfflineTts? _tts;
    private bool _disposed;
    private int _sampleRate;

    /// <summary>
    /// Initialize the TTS model from the local models folder.
    /// </summary>
    public void Initialize()
    {
        var modelsPath = Settings.Tts.ModelsPath;

        var config = new OfflineTtsConfig
        {
            Model = new OfflineTtsModelConfig
            {
                Pocket = new OfflineTtsPocketModelConfig
                {
                    LmFlow = Path.Combine(modelsPath, Settings.Tts.LmFlowFile),
                    LmMain = Path.Combine(modelsPath, Settings.Tts.LmMainFile),
                    Encoder = Path.Combine(modelsPath, Settings.Tts.EncoderFile),
                    Decoder = Path.Combine(modelsPath, Settings.Tts.DecoderFile),
                    TextConditioner = Path.Combine(modelsPath, Settings.Tts.TextConditionerFile),
                    VocabJson = Path.Combine(modelsPath, Settings.Tts.VocabJsonFile),
                    TokenScoresJson = Path.Combine(modelsPath, Settings.Tts.TokenScoresJsonFile)
                },
                NumThreads = Settings.Tts.NumThreads,
                Debug = Settings.Tts.Debug,
                Provider = Settings.Tts.Provider
            }
        };

        _tts = new OfflineTts(config);
        _sampleRate = _tts.SampleRate;
    }

    /// <summary>
    /// Generate audio from text and save to cache.
    /// Use reference audio from .env for voice cloning.
    /// </summary>
    public void GeneratePhrase(string phraseKey, string text)
    {
        var audioData = GenerateInMemory(text);
        var outputPath = Path.Combine(Settings.Audio.CacheDirectory, $"{phraseKey}.wav");
        Directory.CreateDirectory(Settings.Audio.CacheDirectory);
        WriteWavFile(outputPath, audioData, _sampleRate);
    }

    /// <summary>
    /// Generate audio from text and return raw PCM data.
    /// For streaming playback in AI Mode.
    /// </summary>
    public float[] GenerateInMemory(string text)
    {
        if (_tts is null) throw new InvalidOperationException("TtsService not initialized");

        var referenceAudio = LoadReferenceAudio(Settings.Audio.ReferenceVoicePath);

        var genConfig = new OfflineTtsGenerationConfig
        {
            Speed = Settings.Tts.Speed,
            SilenceScale = Settings.Tts.SilenceScale
        };

        if (referenceAudio.Length > 0)
        {
            genConfig.ReferenceAudio = referenceAudio;
            genConfig.ReferenceSampleRate = _sampleRate;
        }

        var callback = new OfflineTtsCallbackProgressWithArg((samples, n, progress, arg) => 1);
        var audio = _tts.GenerateWithConfig(text, genConfig, callback);
        return audio.Samples;
    }

    private static void WriteWavFile(string path, float[] samples, int sampleRate)
    {
        var byteData = new byte[samples.Length * 2];
        for (int i = 0; i < samples.Length; i++)
        {
            var sample = (short)(samples[i] * 32767);
            byteData[i * 2] = (byte)(sample & 0xFF);
            byteData[i * 2 + 1] = (byte)((sample >> 8) & 0xFF);
        }

        using var stream = File.Create(path);
        var writer = new BinaryWriter(stream);
        writer.Write("RIID"u8.ToArray());
        writer.Write(36 + byteData.Length);
        writer.Write("WAVE"u8.ToArray());
        writer.Write("fmt "u8.ToArray());
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)1);
        writer.Write(sampleRate);
        writer.Write(sampleRate * 2);
        writer.Write((short)2);
        writer.Write((short)16);
        writer.Write("data"u8.ToArray());
        writer.Write(byteData.Length);
        writer.Write(byteData);
    }

    public int SampleRate => _sampleRate;

    /// <summary>
    /// Generate multiple phrases in batch.
    /// </summary>
    public void GenerateBatch(Dictionary<string, string> phrases)
    {
        foreach (var kvp in phrases)
        {
            GeneratePhrase(kvp.Key, kvp.Value);
        }
    }

    private static float[] LoadReferenceAudio(string path)
    {
        if (!File.Exists(path))
        {
            return Array.Empty<float>();
        }

        var bytes = File.ReadAllBytes(path);
        var samples = new float[bytes.Length / 2];
        for (int i = 0; i < samples.Length; i++)
        {
            samples[i] = BitConverter.ToInt16(bytes, i * 2) / 32768f;
        }
        return samples;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _tts?.Dispose();
        _disposed = true;
    }
}