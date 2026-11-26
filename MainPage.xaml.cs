using Lab5_Solodovnyk.Services;
using Lab5_Solodovnyk.ViewModels;

namespace Lab5_Solodovnyk;

public partial class MainPage : ContentPage
{
    private readonly StudentViewModel _viewModel;
    private readonly IAppStateService _appState;

    public MainPage(StudentViewModel viewModel, IAppStateService appState)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _appState = appState;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        _appState.Log("MainPage: OnAppearing, виклик LoadCommand");
        _viewModel.LoadCommand.Execute(null);

        // Якщо застосунок запущено за deep link, обробляємо його
        if (DeepLinkHandler.PendingLink is not null)
        {
            await Task.Delay(300);
            await DeepLinkHandler.ProcessPendingAsync();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _appState.Log("MainPage: OnDisappearing (перехід на іншу сторінку або згортання)");
    }
}