using Vorka.Mobile.ViewModels;

namespace Vorka.Mobile.Views;

public partial class CompanyPage : ContentPage
{
    private readonly CompanyViewModel _vm;

    public CompanyPage(CompanyViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadCommand.ExecuteAsync(null);
    }
}
