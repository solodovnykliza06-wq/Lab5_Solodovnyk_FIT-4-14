using Lab5_Solodovnyk.ViewModels;

namespace Lab5_Solodovnyk.Views;

public partial class LogViewerPage : ContentPage
{
    public LogViewerPage(LogViewerViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is LogViewerViewModel vm)
            vm.RefreshCommand.Execute(null);
    }
}