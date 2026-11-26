using Lab5_Solodovnyk.ViewModels;

namespace Lab5_Solodovnyk.Views;

public partial class SettingsPage : ContentPage
{
    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}