using Lab5_Solodovnyk.Data;
using Lab5_Solodovnyk.Services;
using Lab5_Solodovnyk.ViewModels;
using Lab5_Solodovnyk.Views;
using Microsoft.Extensions.Logging;
using Serilog;

namespace Lab5_Solodovnyk;

public static class MauiProgram
{
    // Вставте DSN із панелі Sentry. Порожній рядок вимикає Sentry.
    private const string SentryDsn = "https://068cc69ca0e4293b9bc52070b1f2b1b9@o4512497271898112.ingest.de.sentry.io/4512497307418704";

    public static MauiApp CreateMauiApp()
    {
        // 1. Serilog: консоль + файл із щоденною ротацією (7 файлів)
        const string outputTemplate =
            "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {SourceContext} {Message:lj}{NewLine}{Exception}";

        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console(outputTemplate: outputTemplate)
            .WriteTo.File(
                Path.Combine(FileSystem.AppDataDirectory, "logs", "app-.log"),
                outputTemplate: outputTemplate,
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7)
            .CreateLogger();

        // 2. Глобальні обробники необроблених винятків
        GlobalExceptionHandler.Register();

        Log.Information("Застосунок запускається");

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseSentry(options =>
            {
                options.Dsn = SentryDsn;
                options.Debug = true;            // діагностика самого SDK (для навчання)
                options.SendDefaultPii = false;  // не надсилати персональні дані
                options.TracesSampleRate = 0.0;
            })
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Serilog як провайдер ILogger
        builder.Logging.AddSerilog(Log.Logger);

        // Сервіси
        builder.Services.AddSingleton<IAppStateService, AppStateService>();
        builder.Services.AddSingleton<IEncryptionService, EncryptionService>();
        builder.Services.AddSingleton<IServerApi, ServerApiStub>();
        builder.Services.AddSingleton<ISyncService, SyncService>();
        builder.Services.AddSingleton<ILogReaderService, LogReaderService>();

        // База даних і репозиторій
        builder.Services.AddSingleton<AppDatabase>();
        builder.Services.AddSingleton<IStudentRepository, StudentRepository>();

        // ViewModel-і
        builder.Services.AddSingleton<StudentViewModel>();
        builder.Services.AddTransient<StudentDetailViewModel>();
        builder.Services.AddTransient<SettingsViewModel>();
        builder.Services.AddTransient<LogViewerViewModel>();

        // Сторінки
        builder.Services.AddSingleton<MainPage>();
        builder.Services.AddTransient<StudentDetailPage>();
        builder.Services.AddTransient<SettingsPage>();
        builder.Services.AddTransient<LogViewerPage>();

#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}