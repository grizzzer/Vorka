using Vorka.Mobile.ViewModels;

namespace Vorka.Mobile.Views;

public partial class RewardPage : ContentPage
{
    private readonly RewardViewModel _vm;

    public RewardPage(RewardViewModel vm)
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
