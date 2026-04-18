namespace SaulTTS.Ai;

/// <summary>
/// Saul AI states for animation and behavior control.
/// </summary>
public enum AiState
{
    Idle,
    Listen,
    Think,
    Talk
}

/// <summary>
/// AI mode configuration for behaviors.
/// </summary>
public static class AiSettings
{
    public static int TimeoutMs => Settings.Ai.TimeoutMs;
    public static int NameChancePercent => Settings.User.NameChancePercent;
}