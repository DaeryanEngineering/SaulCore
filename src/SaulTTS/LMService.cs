using System.Net.Http.Json;

namespace SaulTTS;

/// <summary>
/// Service for interacting with LM Studio local LLM server.
/// </summary>
public sealed class LMService : IDisposable
{
    private readonly HttpClient _client;
    private bool _disposed;

    public LMService()
    {
        _client = new HttpClient();
    }

    /// <summary>
    /// Send a message to the LLM and get the response.
    /// Throws on error - caller should log exceptions.
    /// </summary>
    public async Task<string> SendMessageAsync(string message)
    {
        var request = new
        {
            model = Settings.LM.ModelName,
            messages = new[]
            {
                new { role = "user", content = message }
            }
        };

        var response = await _client.PostAsJsonAsync(Settings.LM.ApiUrl, request);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<LMResponse>();
        return result?.Choices?.FirstOrDefault()?.Message?.Content ?? string.Empty;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _client.Dispose();
        _disposed = true;
    }
}

/// <summary>
/// LM Studio API response structure.
/// </summary>
internal class LMResponse
{
    public List<LMChoice>? Choices { get; set; }
}

internal class LMChoice
{
    public LMMessage? Message { get; set; }
}

internal class LMMessage
{
    public string? Content { get; set; }
}