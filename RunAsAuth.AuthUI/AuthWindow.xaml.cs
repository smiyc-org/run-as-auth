using System.IO;
using System.IO.Pipes;
using System.Text.Json;
using System.Threading;
using System.Windows;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using RunAsAuth.Shared;
using RunAsAuth.Shared.Models;

namespace RunAsAuth.AuthUI;

public partial class AuthWindow : Window
{
    private readonly string _pipeName;
    private IpcMessage? _request;
    private AppSettings? _settings;
    private MsalHelper? _msal;
    private CancellationTokenSource _cts = new();
    private DispatcherTimer? _countdownTimer;
    private int _secondsRemaining;

    public AuthWindow(string pipeName)
    {
        _pipeName = pipeName;
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        try
        {
            _settings = LoadSettings();
            _msal = new MsalHelper(_settings);
            _request = await ReceiveRequestFromPipeAsync();

            AppNameLabel.Text = $"Verify your identity to open {_request.DisplayName}";
            TryLoadIcon(_request.IconPath);

            _secondsRemaining = _settings.AuthTimeoutSeconds;
            StartCountdown();
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Initialisation error: {ex.Message}";
            AuthButton.IsEnabled = false;
        }
    }

    private async void AuthButton_Click(object sender, RoutedEventArgs e)
    {
        AuthButton.IsEnabled = false;
        CancelButton.IsEnabled = false;
        StatusLabel.Text = string.Empty;
        StatusLabel.Foreground = System.Windows.Media.Brushes.DarkRed;

        try
        {
            var loginHint = UserIdentityHelper.GetCurrentUserUpn();
            var result = await _msal!.AcquireTokenInteractiveAsync(loginHint, _cts.Token);

            var tokenUpn = result.Account?.Username ?? string.Empty;

            if (!UserIdentityHelper.TokenMatchesLoggedInUser(tokenUpn))
            {
                StatusLabel.Text = "Signed-in account does not match the logged-in Windows user. Please sign in with your work account.";
                AuthButton.IsEnabled = true;
                CancelButton.IsEnabled = true;
                return;
            }

            await SendResultAsync(new IpcResult { Outcome = AuthOutcome.Success, Upn = tokenUpn });
            Application.Current.Shutdown(0);
        }
        catch (Microsoft.Identity.Client.MsalClientException ex)
            when (ex.ErrorCode == "authentication_canceled")
        {
            StatusLabel.Text = "Authentication was cancelled.";
            AuthButton.IsEnabled = true;
            CancelButton.IsEnabled = true;
        }
        catch (OperationCanceledException)
        {
            await SendResultAsync(new IpcResult { Outcome = AuthOutcome.Timeout });
            Application.Current.Shutdown(2);
        }
        catch (Exception ex)
        {
            StatusLabel.Text = $"Authentication failed: {ex.Message}";
            AuthButton.IsEnabled = true;
            CancelButton.IsEnabled = true;
        }
    }

    private async void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        _cts.Cancel();
        _countdownTimer?.Stop();
        await SendResultAsync(new IpcResult { Outcome = AuthOutcome.Cancelled });
        Application.Current.Shutdown(1);
    }

    private void StartCountdown()
    {
        UpdateCountdownLabel();
        _countdownTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _countdownTimer.Tick += (_, _) =>
        {
            _secondsRemaining--;
            UpdateCountdownLabel();
            if (_secondsRemaining <= 0)
            {
                _cts.Cancel();
                _countdownTimer.Stop();
                _ = SendResultAsync(new IpcResult { Outcome = AuthOutcome.Timeout });
                Application.Current.Shutdown(2);
            }
        };
        _countdownTimer.Start();
    }

    private void UpdateCountdownLabel() =>
        CountdownLabel.Text = $"Auto-cancel in {_secondsRemaining}s";

    private void TryLoadIcon(string iconPath)
    {
        try
        {
            if (!File.Exists(iconPath)) return;
            AppIcon.Source = new BitmapImage(new Uri(iconPath));
        }
        catch { }
    }

    private async Task<IpcMessage> ReceiveRequestFromPipeAsync()
    {
        using var pipe = new NamedPipeClientStream(".", _pipeName, PipeDirection.InOut,
            PipeOptions.Asynchronous);

        await pipe.ConnectAsync(5000, _cts.Token);

        using var reader = new StreamReader(pipe, leaveOpen: true);
        var json = await reader.ReadLineAsync(_cts.Token);
        return JsonSerializer.Deserialize<IpcMessage>(json ?? "{}") ?? throw new InvalidDataException("Empty IPC request");
    }

    private async Task SendResultAsync(IpcResult result)
    {
        try
        {
            using var pipe = new NamedPipeClientStream(".", _pipeName + "_result", PipeDirection.Out,
                PipeOptions.Asynchronous);
            await pipe.ConnectAsync(3000);

            using var writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
            await writer.WriteLineAsync(JsonSerializer.Serialize(result));
        }
        catch { }
    }

    private static AppSettings LoadSettings()
    {
        if (!File.Exists(Constants.SettingsFile))
            throw new FileNotFoundException($"Settings file not found: {Constants.SettingsFile}");

        var json = File.ReadAllText(Constants.SettingsFile);
        return JsonSerializer.Deserialize<AppSettings>(json)
               ?? throw new InvalidDataException("Could not parse settings.json");
    }
}
