using SQLite;

namespace Lab5_Solodovnyk.Models;

public class Student
{
    [PrimaryKey]
    public Guid Id { get; set; } = Guid.NewGuid();

    public string FullName { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public double AverageScore { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Зашифроване значення, яке зберігається в БД
    public string CardNumberEncrypted { get; set; } = string.Empty;

    // Відкритий номер квитка лише в пам'яті (у БД не зберігається)
    [Ignore]
    public string StudentCardNumber { get; set; } = string.Empty;
}