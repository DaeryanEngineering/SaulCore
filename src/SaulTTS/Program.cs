using System.Windows.Forms;
using LibVLCSharp.WinForms;
using SaulTTS.Ai;

namespace SaulTTS;

/// <summary>
/// Application entry point - WinForms app for AI Mode.
/// </summary>
public static class Program
{
    private static Form? _form;
    private static VideoView? _videoView;
    private static TextBox? _inputBox;
    private static AiModeService? _aiMode;

    [STAThread]
    public static void Main()
    {
        ApplicationConfiguration.Initialize();

        _form = new Form
        {
            Text = "Saul AI",
            Width = 800,
            Height = 600
        };

        _videoView = new VideoView
        {
            Location = new Point(10, 10),
            Width = 760,
            Height = 420
        };

        _inputBox = new TextBox
        {
            Location = new Point(10, 500),
            Width = 620,
            Multiline = false
        };

        var submitButton = new Button
        {
            Text = "Send",
            Location = new Point(640, 495),
            Width = 130
        };

        submitButton.Click += async (s, e) =>
        {
            if (_inputBox is null) return;
            var message = _inputBox.Text;
            if (_aiMode is not null && !string.IsNullOrWhiteSpace(message))
            {
                _inputBox.Text = string.Empty;
                await _aiMode.ProcessInputAsync(message);
            }
        };

        _form.Controls.Add(_videoView);
        _form.Controls.Add(_inputBox);
        _form.Controls.Add(submitButton);
        _form.Load += OnFormLoad;

        Application.Run(_form);
    }

    private static void OnFormLoad(object? sender, EventArgs e)
    {
        if (_form is null || _inputBox is null || _videoView is null) return;

        _aiMode = new AiModeService(_videoView);
        _aiMode.Initialize(_inputBox);

        _aiMode.OnStateChanged += state =>
        {
            _form.Text = $"Saul AI - {state}";
        };
    }
}