using Vorka.Mobile.ViewModels;

namespace Vorka.Mobile.Views;

public partial class TeamManagementPage : ContentPage
{
    private readonly TeamManagementViewModel _vm;

    public TeamManagementPage(TeamManagementViewModel vm)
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
