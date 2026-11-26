using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using Lab5_Solodovnyk.Data;
using Lab5_Solodovnyk.Services;

namespace Lab5_Solodovnyk.ViewModels;

public class SettingsViewModel : INotifyPropertyChanged
{
    private readonly IAppStateService _appState;
    private readonly IStudentRepository _repository;
    private readonly AppDatabase _database;
    private int _themeIndex;

    public SettingsViewModel(IAppStateService appState, IStudentRepository repository, AppDatabase database)
    {
        _appState = appState;
        _repository = repository;
        _database = database;
        _themeIndex = appState.ThemeIndex;

        GoBackCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
        ShowStoredRowsCommand = new Command(async () => await ShowStoredRowsAsync());
        OpenLogsCommand = new Command(async () => await Shell.Current.GoToAsync("logs"));
    }

    public IReadOnlyList<string> Themes { get; } = new[] { "Системна", "Світла", "Темна" };

    public int ThemeIndex
    {
        get => _themeIndex;
        set
        {
            if (value < 0 || _themeIndex == value) return;

            _themeIndex = value;
            _appState.ThemeIndex = value;
            _appState.ApplyTheme();
            _appState.Log($"Тема змінена: {Themes[value]}");
            OnPropertyChanged(nameof(ThemeIndex));
        }
    }

    public string SessionInfo => $"Сесія розпочата: {_appState.SessionStartedAt:HH:mm:ss}";

    public string DatabasePath => $"Файл БД: {_database.DbPath}";

    public ObservableCollection<string> StoredRows { get; } = new();

    public ObservableCollection<string> EventLog => _appState.EventLog;

    public ICommand GoBackCommand { get; }
    public ICommand ShowStoredRowsCommand { get; }
    public ICommand OpenLogsCommand { get; }

    private async Task ShowStoredRowsAsync()
    {
        try
        {
            StoredRows.Clear();

            foreach (var row in await _repository.GetStoredRowsAsync())
                StoredRows.Add(row);

            if (StoredRows.Count == 0)
                StoredRows.Add("(у таблиці Student немає записів)");

            _appState.Log("Settings: показано вміст таблиці Student (номер квитка зашифровано)");
        }
        catch (Exception ex)
        {
            _appState.Log($"Помилка читання БД: {ex.Message}");
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}