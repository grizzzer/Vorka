using Vorka.Mobile.ViewModels;

namespace Vorka.Mobile.Views;

public partial class CreateProjectPage : ContentPage
{
    public CreateProjectPage(CreateProjectViewModel vm)
    {
        InitializeComponent();
        BindingContext = vm;
    }
}
