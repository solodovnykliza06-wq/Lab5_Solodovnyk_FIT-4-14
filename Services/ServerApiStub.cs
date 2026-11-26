using System.Text.Json;
using Lab5_Solodovnyk.Models;

namespace Lab5_Solodovnyk.Services;

// Дані, які реально відправляються на сервер (номер квитка лише в зашифрованому вигляді)
public record StudentSyncDto(
    Guid Id,
    string FullName,
    string Group,
    double AverageScore,
    DateTime UpdatedAt,
    string CardNumberEncrypted);

public interface IServerApi
{
    int RecordCount { get; }
    Task<bool> PushAsync(SyncQueueItem item);
}

public class ServerApiStub : IServerApi
{
    private readonly Dictionary<Guid, StudentSyncDto> _records = new();
    private readonly IAppStateService _appState;

    public ServerApiStub(IAppStateService appState)
    {
        _appState = appState;
    }

    public int RecordCount => _records.Count;

    public async Task<bool> PushAsync(SyncQueueItem item)
    {
        await Task.Delay(700); // імітація мережевої затримки

        var dto = JsonSerializer.Deserialize<StudentSyncDto>(item.PayloadJson);
        if (dto is null) return true; // пошкоджений запис пропускаємо

        if (item.Operation == "Delete")
        {
            _records.Remove(dto.Id);
            _appState.Log($"Сервер: видалено «{dto.FullName}»");
            return true;
        }

        // Insert / Update: стратегія «останній запис перемагає» (last write wins)
        if (_records.TryGetValue(dto.Id, out var existing) && existing.UpdatedAt > dto.UpdatedAt)
        {
            _appState.Log($"Сервер: конфлікт для «{dto.FullName}», на сервері новіша версія, її збережено (last write wins)");
            return true;
        }

        _records[dto.Id] = dto;
        _appState.Log($"Сервер: збережено «{dto.FullName}» ({item.Operation})");
        return true;
    }
}