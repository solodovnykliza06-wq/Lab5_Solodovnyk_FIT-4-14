using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using Lab5_Solodovnyk.Data;
using Lab5_Solodovnyk.Models;
using Lab5_Solodovnyk.Services;
using Microsoft.Extensions.Logging;

namespace Lab5_Solodovnyk.ViewModels;

public class StudentViewModel : INotifyPropertyChanged, IQueryAttributable
{
    private readonly IAppStateService _appState;
    private readonly IStudentRepository _repository;
    private readonly ISyncService _sync;
    private readonly IServerApi _server;
    private readonly ILogger<StudentViewModel> _logger;
    private readonly SemaphoreSlim _dbLock = new(1, 1);

    private readonly Student _student = new();   // буфер полів форми
    private Student? _selectedStudent;
    private object? _lastHandled;

    public StudentViewModel(
        IAppStateService appState,
        IStudentRepository repository,
        ISyncService sync,
        IServerApi server,
        ILogger<StudentViewModel> logger)
    {
        _appState = appState;
        _repository = repository;
        _sync = sync;
        _server = server;
        _logger = logger;

        AddStudentCommand = new Command(async () => await AddStudentAsync(), CanAddStudent);
        OpenDetailsCommand = new Command<Student>(async (student) => await OpenDetailsAsync(student));
        OpenSettingsCommand = new Command(async () => await Shell.Current.GoToAsync("settings"));
        LoadCommand = new Command(async () => await LoadAsync());

        _sync.StatusChanged += (s, e) => MainThread.BeginInvokeOnMainThread(() =>
        {
            OnPropertyChanged(nameof(SyncStatus));
            OnPropertyChanged(nameof(IsOfflineMode));
        });

        RestoreDraft();
    }

    // ----- Поля форми -----
    public string FullName
    {
        get => _student.FullName;
        set
        {
            if (_student.FullName != value)
            {
                _student.FullName = value;
                OnPropertyChanged(nameof(FullName));
                OnPropertyChanged(nameof(Greeting));
                ((Command)AddStudentCommand).ChangeCanExecute();
            }
        }
    }

    public string Group
    {
        get => _student.Group;
        set
        {
            if (_student.Group != value)
            {
                _student.Group = value;
                OnPropertyChanged(nameof(Group));
                OnPropertyChanged(nameof(Greeting));
            }
        }
    }

    public double AverageScore
    {
        get => _student.AverageScore;
        set
        {
            if (_student.AverageScore != value)
            {
                _student.AverageScore = value;
                OnPropertyChanged(nameof(AverageScore));
                OnPropertyChanged(nameof(IsHighScore));
            }
        }
    }

    public string StudentCardNumber
    {
        get => _student.StudentCardNumber;
        set
        {
            if (_student.StudentCardNumber != value)
            {
                _student.StudentCardNumber = value;
                OnPropertyChanged(nameof(StudentCardNumber));
            }
        }
    }

    public Student? SelectedStudent
    {
        get => _selectedStudent;
        set
        {
            if (_selectedStudent != value)
            {
                _selectedStudent = value;
                OnPropertyChanged(nameof(SelectedStudent));
            }
        }
    }

    public string Greeting => $"Студент: {FullName}, група {Group}";

    public bool IsHighScore => AverageScore >= 4.0;

    // ----- Синхронізація -----
    public bool IsOfflineMode
    {
        get => _sync.SimulatedOffline;
        set
        {
            if (_sync.SimulatedOffline == value) return;
            _sync.SimulatedOffline = value;
            _logger.LogInformation("Режим офлайн (імітація): {Offline}", value);
            OnPropertyChanged(nameof(IsOfflineMode));
            OnPropertyChanged(nameof(SyncStatus));
        }
    }

    public string SyncStatus =>
        $"Мережа: {(_sync.IsOnline ? "онлайн" : "офлайн")}  |  У черзі: {_sync.PendingCount}  |  На сервері: {_server.RecordCount}";

    // ----- Колекція та команди -----
    public ObservableCollection<Student> Students { get; } = new();

    public ICommand AddStudentCommand { get; }
    public ICommand OpenDetailsCommand { get; }
    public ICommand OpenSettingsCommand { get; }
    public ICommand LoadCommand { get; }

    // ----- Стан форми (зберігається при згортанні; номер квитка не зберігається) -----
    public void SaveDraft() => _appState.SaveDraft(FullName, Group, AverageScore);

    public void RestoreDraft()
    {
        var draft = _appState.LoadDraft();
        FullName = draft.FullName;
        Group = draft.Group;
        AverageScore = draft.AverageScore;
    }

    // ----- READ -----
    private async Task LoadAsync()
    {
        _logger.LogDebug("Початок завантаження списку студентів");

        await _dbLock.WaitAsync();
        try
        {
            var students = await _repository.GetAllAsync();

            Students.Clear();
            foreach (var student in students)
                Students.Add(student);

            _logger.LogInformation("Список завантажено, студентів: {Count}", Students.Count);
            _appState.Log($"LoadCommand: з БД завантажено студентів: {Students.Count}");
            await _sync.RefreshAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка завантаження списку студентів");
            _appState.Log($"Помилка завантаження з БД: {ex.Message}");
        }
        finally
        {
            _dbLock.Release();
        }

        _ = _sync.SyncAsync();
    }

    // ----- CREATE -----
    private bool CanAddStudent() => !string.IsNullOrWhiteSpace(FullName);

    private async Task AddStudentAsync()
    {
        if (string.IsNullOrWhiteSpace(FullName))
        {
            _logger.LogWarning("Спроба додати студента з порожнім ПІБ");
            return;
        }

        var student = new Student
        {
            FullName = FullName.Trim(),
            Group = Group,
            AverageScore = AverageScore,
            StudentCardNumber = StudentCardNumber
        };

        await _dbLock.WaitAsync();
        try
        {
            await _repository.SaveAsync(student);
            Students.Add(student);

            _logger.LogInformation("Додано студента {StudentId}", student.Id);
            _appState.Log($"БД: додано «{student.FullName}»");
            await _sync.EnqueueAsync("Insert", student);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка додавання студента");
            _appState.Log($"Помилка додавання: {ex.Message}");
        }
        finally
        {
            _dbLock.Release();
        }

        FullName = string.Empty;
        Group = string.Empty;
        StudentCardNumber = string.Empty;
    }

    // ----- Навігація на сторінку деталей -----
    private async Task OpenDetailsAsync(Student? student)
    {
        if (student is null) return;

        _logger.LogDebug("Відкриття деталей студента {StudentId}", student.Id);
        SelectedStudent = null;

        var parameters = new Dictionary<string, object>
        {
            { "SelectedStudent", student }
        };

        await Shell.Current.GoToAsync("studentdetail", parameters);
    }

    // ----- UPDATE / DELETE: результат повертається зі сторінки деталей -----
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("UpdatedStudent", out var u)
            && u is Student updated
            && !ReferenceEquals(updated, _lastHandled))
        {
            _lastHandled = updated;
            _ = UpdateStudentAsync(updated);
        }
        else if (query.TryGetValue("DeletedStudent", out var d)
            && d is Student deleted
            && !ReferenceEquals(deleted, _lastHandled))
        {
            _lastHandled = deleted;
            _ = DeleteStudentAsync(deleted);
        }
    }

    private async Task UpdateStudentAsync(Student updated)
    {
        await _dbLock.WaitAsync();
        try
        {
            await _repository.SaveAsync(updated);

            for (int i = 0; i < Students.Count; i++)
            {
                if (Students[i].Id == updated.Id)
                {
                    Students[i] = updated;
                    break;
                }
            }

            _logger.LogInformation("Оновлено студента {StudentId}", updated.Id);
            _appState.Log($"БД: оновлено «{updated.FullName}»");
            await _sync.EnqueueAsync("Update", updated);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка оновлення студента {StudentId}", updated.Id);
            _appState.Log($"Помилка оновлення: {ex.Message}");
        }
        finally
        {
            _dbLock.Release();
        }
    }

    private async Task DeleteStudentAsync(Student deleted)
    {
        await _dbLock.WaitAsync();
        try
        {
            await _repository.DeleteAsync(deleted);

            var existing = Students.FirstOrDefault(s => s.Id == deleted.Id);
            if (existing is not null)
                Students.Remove(existing);

            _logger.LogInformation("Видалено студента {StudentId}", deleted.Id);
            _appState.Log($"БД: видалено «{deleted.FullName}»");
            await _sync.EnqueueAsync("Delete", deleted);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Помилка видалення студента {StudentId}", deleted.Id);
            _appState.Log($"Помилка видалення: {ex.Message}");
        }
        finally
        {
            _dbLock.Release();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}