using Vorka.Mobile.ViewModels;

namespace Vorka.Mobile.Views;

public partial class TaskEditPage : ContentPage
{
    private readonly TaskEditViewModel _vm;

    public TaskEditPage(TaskEditViewModel vm)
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
