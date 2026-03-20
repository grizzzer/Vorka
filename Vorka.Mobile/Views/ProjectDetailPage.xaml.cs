using Vorka.Mobile.ViewModels;

namespace Vorka.Mobile.Views;

public partial class ProjectDetailPage : ContentPage
{
    private readonly ProjectDetailViewModel _vm;

    public ProjectDetailPage(ProjectDetailViewModel vm)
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
