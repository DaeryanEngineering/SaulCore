using System.Windows.Forms;

namespace SaulTTS.Ai;

/// <summary>
/// Monitors TextBox for user input to interrupt AI processing.
/// </summary>
public sealed class InterruptService : IDisposable
{
    private TextBox? _inputBox;
    private CancellationTokenSource? _cts;
    private bool _disposed;
    private bool _isMonitoring;

    public event Action? OnInterruptDetected;

    public bool IsInterrupted => _cts?.IsCancellationRequested ?? false;

    public void StartMonitoring(TextBox inputBox)
    {
        _inputBox = inputBox;
        _cts = new CancellationTokenSource();
        _isMonitoring = true;
        _inputBox.KeyDown += OnKeyDown;
    }

    public void StopMonitoring()
    {
        if (_inputBox is null) return;
        _inputBox.KeyDown -= OnKeyDown;
        _isMonitoring = false;
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (!_isMonitoring) return;

        TriggerInterrupt();
    }

    public void TriggerInterrupt()
    {
        if (_cts is null || _cts.IsCancellationRequested) return;

        _cts.Cancel();
        OnInterruptDetected?.Invoke();
    }

    public CancellationToken GetToken()
    {
        _cts = new CancellationTokenSource();
        return _cts.Token;
    }

    public void Reset()
    {
        _cts?.Dispose();
        _cts = null;
    }

    public void Dispose()
    {
        if (_disposed) return;
        StopMonitoring();
        _cts?.Dispose();
        _disposed = true;
    }
}