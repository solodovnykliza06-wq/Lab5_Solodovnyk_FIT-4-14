using Lab5_Solodovnyk.Models;
using Lab5_Solodovnyk.Services;
using Microsoft.Extensions.Logging;

namespace Lab5_Solodovnyk.Data;

public interface IStudentRepository
{
    Task<List<Student>> GetAllAsync();
    Task<Student?> GetByIdAsync(Guid id);
    Task<int> SaveAsync(Student student);
    Task<int> DeleteAsync(Student student);
    Task<List<string>> GetStoredRowsAsync();
}

public class StudentRepository : IStudentRepository
{
    private readonly AppDatabase _database;
    private readonly IEncryptionService _encryption;
    private readonly ILogger<StudentRepository> _logger;

    public StudentRepository(
        AppDatabase database,
        IEncryptionService encryption,
        ILogger<StudentRepository> logger)
    {
        _database = database;
        _encryption = encryption;
        _logger = logger;
    }

    public async Task<List<Student>> GetAllAsync()
    {
        _logger.LogDebug("Читання списку студентів з БД");

        var db = await _database.GetConnectionAsync();
        var students = await db.Table<Student>().OrderBy(s => s.FullName).ToListAsync();

        foreach (var student in students)
        {
            student.StudentCardNumber = await _encryption.DecryptAsync(student.CardNumberEncrypted);

            if (string.IsNullOrEmpty(student.StudentCardNumber)
                && !string.IsNullOrEmpty(student.CardNumberEncrypted))
            {
                _logger.LogWarning(
                    "Не вдалося розшифрувати номер квитка студента {StudentId}", student.Id);
            }
        }

        _logger.LogInformation("З БД прочитано студентів: {Count}", students.Count);
        return students;
    }

    public async Task<Student?> GetByIdAsync(Guid id)
    {
        _logger.LogDebug("Читання студента {StudentId} з БД", id);

        var db = await _database.GetConnectionAsync();
        var student = await db.FindAsync<Student>(id);

        if (student is null)
        {
            _logger.LogWarning("Студента {StudentId} не знайдено в БД", id);
            return null;
        }

        student.StudentCardNumber = await _encryption.DecryptAsync(student.CardNumberEncrypted);
        return student;
    }

    public async Task<int> SaveAsync(Student student)
    {
        try
        {
            var db = await _database.GetConnectionAsync();

            student.UpdatedAt = DateTime.UtcNow;
            student.CardNumberEncrypted = await _encryption.EncryptAsync(student.StudentCardNumber);

            var exists = await db.FindAsync<Student>(student.Id) is not null;
            var result = exists ? await db.UpdateAsync(student) : await db.InsertAsync(student);

            _logger.LogInformation(
                "Студента {StudentId} збережено ({Mode})", student.Id, exists ? "оновлення" : "додавання");

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Не вдалося зберегти студента {StudentId}", student.Id);
            throw;
        }
    }

    public async Task<int> DeleteAsync(Student student)
    {
        try
        {
            var db = await _database.GetConnectionAsync();
            var result = await db.DeleteAsync(student);

            _logger.LogInformation("Студента {StudentId} видалено з БД", student.Id);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Не вдалося видалити студента {StudentId}", student.Id);
            throw;
        }
    }

    // Для демонстрації: як дані реально лежать у БД
    public async Task<List<string>> GetStoredRowsAsync()
    {
        var db = await _database.GetConnectionAsync();
        var students = await db.Table<Student>().ToListAsync();

        return students
            .Select(s => $"{s.FullName} → {(string.IsNullOrEmpty(s.CardNumberEncrypted) ? "(порожньо)" : s.CardNumberEncrypted)}")
            .ToList();
    }
}