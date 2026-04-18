namespace SaulTTS.Ai;

/// <summary>
/// Manages AI state transitions.
/// </summary>
public sealed class AiStateManager
{
    private AiState _currentState = AiState.Idle;

    public event Action<AiState>? OnStateChanged;

    public AiState CurrentState => _currentState;

    public void SetState(AiState newState, Action<AiState>? playVideo)
    {
        if (_currentState == newState) return;
        _currentState = newState;
        playVideo?.Invoke(newState);
        OnStateChanged?.Invoke(newState);
    }

    public bool IsInState(AiState state) => _currentState == state;
}