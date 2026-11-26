using System.Text.Json;
using Lab5_Solodovnyk.Data;
using Lab5_Solodovnyk.Models;

namespace Lab5_Solodovnyk.Services;

public interface ISyncService
{
    bool SimulatedOffline { get; set; }
    bool IsOnline { get; }
    int PendingCount { get; }
    event EventHandler? StatusChanged;

    Task RefreshAsync();
    Task EnqueueAsync(string operation, Student student);
    Task SyncAsync();
}

public class SyncService : ISyncService
{
    private readonly AppDatabase _database;
    private readonly IServerApi _api;
    private readonly IAppStateService _appState;
    private readonly SemaphoreSlim _syncLock = new(1, 1);
    private bool _simulatedOffline;

    public SyncService(AppDatabase database, IServerApi api, IAppStateService appState)
    {
        _database = database;
        _api = api;
        _appState = appState;

        try
        {
            Connectivity.Current.ConnectivityChanged += async (s, e) =>
            {
                _appState.Log($"Мережа змінилась: {e.NetworkAccess}");
                RaiseStatusChanged();
                if (IsOnline) await SyncAsync();
            };
        }
        catch (Exception ex)
        {
            _appState.Log($"Connectivity недоступний: {ex.Message}");
        }
    }

    public int PendingCount { get; private set; }

    public bool SimulatedOffline
    {
        get => _simulatedOffline;
        set
        {
            if (_simulatedOffline == value) return;

            _simulatedOffline = value;
            _appState.Log(value ? "Режим: ОФЛАЙН (імітація)" : "Режим: ОНЛАЙН");
            RaiseStatusChanged();

            if (!value) _ = SyncAsync();
        }
    }

    public bool IsOnline =>
        !_simulatedOffline && Connectivity.Current.NetworkAccess != NetworkAccess.None;

    public event EventHandler? StatusChanged;

    private void RaiseStatusChanged() => StatusChanged?.Invoke(this, EventArgs.Empty);

    public async Task RefreshAsync()
    {
        var db = await _database.GetConnectionAsync();
        PendingCount = await db.Table<SyncQueueItem>().CountAsync();
        RaiseStatusChanged();
    }

    // Кожна CRUD-операція спершу потрапляє в чергу (offline-first)
    public async Task EnqueueAsync(string operation, Student student)
    {
        var db = await _database.GetConnectionAsync();

        var dto = new StudentSyncDto(
            student.Id,
            student.FullName,
            student.Group,
            student.AverageScore,
            student.UpdatedAt,
            student.CardNumberEncrypted);

        await db.InsertAsync(new SyncQueueItem
        {
            EntityType = "Student",
            Operation = operation,
            PayloadJson = JsonSerializer.Serialize(dto),
            CreatedAt = DateTime.UtcNow
        });

        _appState.Log($"SyncQueue: додано {operation} («{student.FullName}»)");
        await RefreshAsync();

        if (IsOnline)
            _ = SyncAsync();
        else
            _appState.Log("Мережі немає: зміну збережено в черзі, відправимо пізніше");
    }

    // Відправка черги на сервер при появі з'єднання
    public async Task SyncAsync()
    {
        if (!IsOnline) return;
        if (!await _syncLock.WaitAsync(0)) return; // синхронізація вже виконується

        try
        {
            var db = await _database.GetConnectionAsync();

            while (IsOnline)
            {
                var item = await db.Table<SyncQueueItem>().OrderBy(i => i.Id).FirstOrDefaultAsync();
                if (item is null) break;

                _appState.Log($"Sync: відправляємо {item.Operation} (запис черги №{item.Id})");

                var success = await _api.PushAsync(item);
                if (!success)
                {
                    _appState.Log("Sync: помилка відправки, спробуємо пізніше");
                    break;
                }

                await db.DeleteAsync(item);   // успішно оброблений запис видаляється з черги
                await RefreshAsync();
            }
        }
        catch (Exception ex)
        {
            _appState.Log($"Sync: помилка {ex.Message}");
        }
        finally
        {
            _syncLock.Release();
        }

        await RefreshAsync();
    }
}