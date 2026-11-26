using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.Json;
using Lab5_Solodovnyk.Models;

namespace Lab5_Solodovnyk.Services;

public class AppStateService : IAppStateService
{
    private const string ThemeKey = "app_theme";
    private const string DraftNameKey = "draft_fullname";
    private const string DraftGroupKey = "draft_group";
    private const string DraftScoreKey = "draft_score";
    private const string StudentsKey = "students_json";

    public DateTime SessionStartedAt { get; } = DateTime.Now;

    public ObservableCollection<string> EventLog { get; } = new();

    // 0 = системна, 1 = світла, 2 = темна
    public int ThemeIndex
    {
        get => Preferences.Get(ThemeKey, 0);
        set => Preferences.Set(ThemeKey, value);
    }

    public void Log(string message)
    {
        var line = $"{DateTime.Now:HH:mm:ss}  {message}";
        Debug.WriteLine(line);
        Console.WriteLine(line);

        if (MainThread.IsMainThread)
            EventLog.Insert(0, line);
        else
            MainThread.BeginInvokeOnMainThread(() => EventLog.Insert(0, line));
    }

    public void ApplyTheme()
    {
        if (Application.Current is null) return;

        Application.Current.UserAppTheme = ThemeIndex switch
        {
            1 => AppTheme.Light,
            2 => AppTheme.Dark,
            _ => AppTheme.Unspecified
        };
    }

    public void SaveDraft(string fullName, string group, double averageScore)
    {
        Preferences.Set(DraftNameKey, fullName);
        Preferences.Set(DraftGroupKey, group);
        Preferences.Set(DraftScoreKey, averageScore);
    }

    public (string FullName, string Group, double AverageScore) LoadDraft() =>
        (Preferences.Get(DraftNameKey, string.Empty),
         Preferences.Get(DraftGroupKey, string.Empty),
         Preferences.Get(DraftScoreKey, 0.0));

    public void SaveStudents(IEnumerable<Student> students) =>
        Preferences.Set(StudentsKey, JsonSerializer.Serialize(students.ToList()));

    public List<Student> LoadStudents()
    {
        var json = Preferences.Get(StudentsKey, string.Empty);
        if (string.IsNullOrWhiteSpace(json)) return new List<Student>();

        try
        {
            return JsonSerializer.Deserialize<List<Student>>(json) ?? new List<Student>();
        }
        catch (JsonException)
        {
            return new List<Student>();
        }
    }
}