using Microsoft.Extensions.DependencyInjection;

namespace Lab5_Solodovnyk.Services;

public static class DeepLinkHandler
{
    public const string Scheme = "studentapp";

    public static string? PendingLink { get; private set; }

    public static void Handle(string link)
    {
        Log($"Deep link отримано: {link}");
        PendingLink = link;
        MainThread.BeginInvokeOnMainThread(async () => await ProcessPendingAsync());
    }

    public static async Task ProcessPendingAsync()
    {
        if (PendingLink is null || Shell.Current is null) return;

        var link = PendingLink;
        PendingLink = null;

        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri)
            || uri.Scheme != Scheme
            || uri.Host != "student"
            || !Guid.TryParse(uri.AbsolutePath.Trim('/'), out var id))
        {
            Log($"Deep link не розпізнано: {link}");
            return;
        }

        Log($"Deep link: відкриваємо студента {id}");
        await Shell.Current.GoToAsync("studentdetail", new Dictionary<string, object> { { "StudentId", id } });
    }

    private static void Log(string message) =>
        IPlatformApplication.Current?.Services.GetService<IAppStateService>()?.Log(message);
}