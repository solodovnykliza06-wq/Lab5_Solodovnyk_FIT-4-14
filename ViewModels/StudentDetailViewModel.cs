using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Lab5_Solodovnyk.Data;
using Lab5_Solodovnyk.Models;
using Lab5_Solodovnyk.Services;

namespace Lab5_Solodovnyk.ViewModels;

public class StudentDetailViewModel : IQueryAttributable, INotifyPropertyChanged
{
    private readonly IAppStateService _appState;
    private readonly IStudentRepository _repository;
    private Guid _id;
    private string _fullName = string.Empty;
    private string _group = string.Empty;
    private string _cardNumber = string.Empty;
    private double _averageScore;

    public StudentDetailViewModel(IAppStateService appState, IStudentRepository repository)
    {
        _appState = appState;
        _repository = repository;

        GoBackCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
        SaveCommand = new Command(async () => await SaveAsync());
        DeleteCommand = new Command(async () => await DeleteAsync());
        CopyLinkCommand = new Command(async () => await CopyLinkAsync());
    }

    public string FullName
    {
        get => _fullName;
        private set => SetField(ref _fullName, value);
    }

    public string Group
    {
        get => _group;
        private set => SetField(ref _group, value);
    }

    public string StudentCardNumber
    {
        get => _cardNumber;
        private set => SetField(ref _cardNumber, value);
    }

    public double AverageScore
    {
        get => _averageScore;
        set => SetField(ref _averageScore, Math.Round(value, 1));
    }

    public string DeepLink =>
        _id == Guid.Empty ? string.Empty : $"{DeepLinkHandler.Scheme}://student/{_id}";

    public ICommand GoBackCommand { get; }
    public ICommand SaveCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand CopyLinkCommand { get; }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("SelectedStudent", out var value) && value is Student student)
        {
            Load(student);
        }
        else if (query.TryGetValue("StudentId", out var idValue) && idValue is Guid id)
        {
            // Відкриття за deep link: читаємо студента з БД
            _ = LoadByIdAsync(id);
        }
    }

    private async Task LoadByIdAsync(Guid id)
    {
        try
        {
            var student = await _repository.GetByIdAsync(id);

            if (student is not null)
                Load(student);
            else
                _appState.Log($"Deep link: студента {id} не знайдено в БД");
        }
        catch (Exception ex)
        {
            _appState.Log($"Помилка читання з БД: {ex.Message}");
        }
    }

    private void Load(Student student)
    {
        _id = student.Id;
        FullName = student.FullName;
        Group = student.Group;
        StudentCardNumber = student.StudentCardNumber;
        AverageScore = student.AverageScore;
        OnPropertyChanged(nameof(DeepLink));
    }

    private Student ToStudent() => new()
    {
        Id = _id,
        FullName = FullName,
        Group = Group,
        AverageScore = AverageScore,
        StudentCardNumber = StudentCardNumber
    };

    private async Task SaveAsync()
    {
        var parameters = new Dictionary<string, object>
        {
            { "UpdatedStudent", ToStudent() }
        };

        await Shell.Current.GoToAsync("..", parameters);
    }

    private async Task DeleteAsync()
    {
        var confirmed = await Shell.Current.DisplayAlert(
            "Видалення", $"Видалити студента «{FullName}»?", "Так", "Ні");

        if (!confirmed) return;

        var parameters = new Dictionary<string, object>
        {
            { "DeletedStudent", ToStudent() }
        };

        await Shell.Current.GoToAsync("..", parameters);
    }

    private async Task CopyLinkAsync()
    {
        await Clipboard.Default.SetTextAsync(DeepLink);
        _appState.Log($"Посилання скопійовано: {DeepLink}");
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(string? propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        OnPropertyChanged(propertyName);
    }
}