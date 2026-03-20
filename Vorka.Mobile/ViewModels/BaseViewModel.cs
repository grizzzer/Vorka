using CommunityToolkit.Mvvm.ComponentModel;

namespace Vorka.Mobile.ViewModels;

/// <summary>
/// Базовый ViewModel с поддержкой состояния загрузки и ошибок
/// </summary>
public partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private bool _hasError;

    protected void SetError(string message)
    {
        ErrorMessage = message;
        HasError = true;
    }

    protected void ClearError()
    {
        ErrorMessage = null;
        HasError = false;
    }
}
