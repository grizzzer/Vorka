using Vorka.Mobile.ViewModels;

namespace Vorka.Mobile.Views;

public partial class TasksPage : ContentPage
{
    private readonly TasksViewModel _vm;

    public TasksPage(TasksViewModel vm)
    {
        InitializeComponent();
        BindingContext = _vm = vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _vm.LoadTasksCommand.ExecuteAsync(null);
    }
}
