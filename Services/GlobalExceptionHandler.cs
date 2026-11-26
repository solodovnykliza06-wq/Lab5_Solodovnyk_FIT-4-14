using Serilog;

namespace Lab5_Solodovnyk.Services;

public static class GlobalExceptionHandler
{
    public static void Register()
    {
        // Необроблені винятки в будь-якому потоці
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            var ex = e.ExceptionObject as Exception;
            Log.Fatal(ex, "Необроблений виняток у AppDomain (IsTerminating={IsTerminating})", e.IsTerminating);

            if (e.IsTerminating)
                Log.CloseAndFlush(); // гарантуємо запис у файл перед завершенням
        };

        // Винятки у фонових Task, які ніхто не спостерігав
        TaskScheduler.UnobservedTaskException += (s, e) =>
        {
            Log.Error(e.Exception, "Необроблений виняток у Task");
            e.SetObserved();
        };
    }
}