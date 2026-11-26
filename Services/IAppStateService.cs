using System.Collections.ObjectModel;
using Lab5_Solodovnyk.Models;

namespace Lab5_Solodovnyk.Services;

public interface IAppStateService
{
    DateTime SessionStartedAt { get; }
    ObservableCollection<string> EventLog { get; }
    int ThemeIndex { get; set; }

    void Log(string message);
    void ApplyTheme();

    void SaveDraft(string fullName, string group, double averageScore);
    (string FullName, string Group, double AverageScore) LoadDraft();

    void SaveStudents(IEnumerable<Student> students);
    List<Student> LoadStudents();
}