using Lab5_Solodovnyk.ViewModels;

namespace Lab5_Solodovnyk.Views;

public partial class StudentDetailPage : ContentPage, IQueryAttributable
{
    public StudentDetailPage(StudentDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (BindingContext is IQueryAttributable viewModel)
            viewModel.ApplyQueryAttributes(query);
    }
}