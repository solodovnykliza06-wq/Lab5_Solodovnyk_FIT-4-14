using Lab5_Solodovnyk.Services;
using Lab5_Solodovnyk.ViewModels;

namespace Lab5_Solodovnyk;

public partial class App : Application
{
    private readonly IAppStateService _appState;
    private readonly StudentViewModel _studentViewModel;

    public App(IAppStateService appState, StudentViewModel studentViewModel)
    {
        InitializeComponent();
        _appState = appState;
        _studentViewModel = studentViewModel;
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        _appState.ApplyTheme(); // застосовуємо збережену тему
        _appState.Log("App: Created (застосунок створено)");

        var window = new Window(new AppShell());

        window.Created += (s, e) => _appState.Log("Window: Created");
        window.Activated += (s, e) => _appState.Log("Window: Activated (на передньому плані)");

        window.Deactivated += (s, e) =>
        {
            _appState.Log("Window: Deactivated (втрачено фокус), стан форми збережено");
            _studentViewModel.SaveDraft();
        };

        window.Stopped += (s, e) =>
        {
            _appState.Log("Window: Stopped (згорнуто у фон), стан форми збережено");
            _studentViewModel.SaveDraft();
        };

        window.Resumed += (s, e) =>
        {
            _appState.Log("Window: Resumed (повернення), стан форми відновлено");
            _studentViewModel.RestoreDraft();
        };

        window.Destroying += (s, e) =>
        {
            _appState.Log("Window: Destroying (завершення), стан форми збережено");
            _studentViewModel.SaveDraft();
        };

        return window;
    }
}