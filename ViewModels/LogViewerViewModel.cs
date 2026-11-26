using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Lab5_Solodovnyk.Services;
using Microsoft.Extensions.Logging;
using Sentry;

namespace Lab5_Solodovnyk.ViewModels;

public class LogViewerViewModel : INotifyPropertyChanged
{
    private static readonly string?[] LevelCodes = { null, "DBG", "INF", "WRN", "ERR", "FTL" };
    private static readonly int[] CountValues = { 20, 50, 100, 200 };

    private readonly ILogReaderService _reader;
    private readonly ILogger<LogViewerViewModel> _logger;
    private int _levelIndex;
    private int _countIndex = 1;
    private string _summary = string.Empty;

    public LogViewerViewModel(ILogReaderService reader, ILogger<LogViewerViewModel> logger)
    {
        _reader = reader;
        _logger = logger;

        RefreshCommand = new Command(async () => await RefreshAsync());
        GenerateTestLogsCommand = new Command(async () => await GenerateTestLogsAsync());
        SimulateTaskExceptionCommand = new Command(async () => await SimulateTaskExceptionAsync());
        SimulateCrashCommand = new Command(async () => await SimulateCrashAsync());
        SendSentryEventCommand = new Command(SendSentryEvent);
        CopyCommand = new Command(async () => await CopyAsync());
        GoBackCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
    }

    public IReadOnlyList<string> Levels { get; } =
        new[] { "Усі", "Debug", "Information", "Warning", "Error", "Fatal" };

    public IReadOnlyList<string> Counts { get; } = new[] { "20", "50", "100", "200" };

    public int SelectedLevelIndex
    {
        get => _levelIndex;
        set
        {
            if (value < 0 || value == _levelIndex) return;
            _levelIndex = value;
            OnPropertyChanged();
            _ = RefreshAsync();
        }
    }

    public int SelectedCountIndex
    {
        get => _countIndex;
        set
        {
            if (value < 0 || value == _countIndex) return;
            _countIndex = value;
            OnPropertyChanged();
            _ = RefreshAsync();
        }
    }

    public string LogDirectory => $"Папка логів: {_reader.LogDirectory}";

    public string Summary
    {
        get => _summary;
        private set
        {
            _summary = value;
            OnPropertyChanged();
        }
    }

    public ObservableCollection<LogEntry> Entries { get; } = new();

    public ICommand RefreshCommand { get; }
    public ICommand GenerateTestLogsCommand { get; }
    public ICommand SimulateTaskExceptionCommand { get; }
    public ICommand SimulateCrashCommand { get; }
    public ICommand SendSentryEventCommand { get; }
    public ICommand CopyCommand { get; }
    public ICommand GoBackCommand { get; }

    private async Task RefreshAsync()
    {
        try
        {
            var entries = await _reader.ReadLastAsync(CountValues[_countIndex], LevelCodes[_levelIndex]);

            Entries.Clear();
            foreach (var entry in entries)
                Entries.Add(entry);

            Summary = $"Показано записів: {Entries.Count}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Не вдалося прочитати лог-файл");
        }
    }

    // Записи різних рівнів для перевірки журналу та фільтра
    private async Task GenerateTestLogsAsync()
    {
        _logger.LogDebug("Тестовий запис рівня Debug");
        _logger.LogInformation("Тестовий запис рівня Information");
        _logger.LogWarning("Тестовий запис рівня Warning: перевищено ліміт спроб");
        _logger.LogError(new InvalidOperationException("Тестова помилка"), "Тестовий запис рівня Error");

        await RefreshAsync();
    }

    // Необроблений виняток у фоновій задачі (п. 4 завдання)
    private async Task SimulateTaskExceptionAsync()
    {
        _logger.LogInformation("Симуляція: необроблений виняток у фоновій задачі");

        FireAndForgetFault();

        // UnobservedTaskException спрацьовує після збирання сміття
        await Task.Delay(500);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        await Task.Delay(500);

        await RefreshAsync();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void FireAndForgetFault()
    {
        _ = Task.Run(() => throw new InvalidOperationException("Тестовий виняток у фоновій задачі"));
    }

    // Штучний краш застосунку (п. 5 завдання)
    private async Task SimulateCrashAsync()
    {
        var confirmed = await Shell.Current.DisplayAlert(
            "Штучний краш", "Застосунок аварійно завершиться. Продовжити?", "Так", "Ні");

        if (!confirmed) return;

        _logger.LogWarning("Симуляція: штучний краш застосунку");

        var thread = new Thread(() =>
            throw new InvalidOperationException("Штучний краш для перевірки crash-звіту"));
        thread.Start();
    }

    // Подія в Sentry без краша: перевірка, що DSN працює
    private void SendSentryEvent()
    {
        SentrySdk.CaptureException(new InvalidOperationException("Тестова подія Lab5 (без краша)"));
        _logger.LogInformation("Sentry: тестову подію надіслано");
    }

    private async Task CopyAsync()
    {
        var text = string.Join(Environment.NewLine, Entries.Reverse().Select(e => e.Raw));
        await Clipboard.Default.SetTextAsync(text);
        _logger.LogInformation("Скопійовано {Count} записів журналу в буфер обміну", Entries.Count);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}