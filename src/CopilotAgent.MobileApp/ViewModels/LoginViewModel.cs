using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CopilotAgent.MobileApp.Services;
using CopilotAgent.MobileApp.Views;

namespace CopilotAgent.MobileApp.ViewModels;

public partial class LoginViewModel(IAuthService authService) : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string? _errorMessage;

    [RelayCommand]
    private async Task SignInAsync()
    {
        if (IsBusy) return;

        IsBusy = true;
        ErrorMessage = null;

        try
        {
            var result = await authService.SignInAsync();
            if (result is not null)
            {
                await Shell.Current.GoToAsync($"//{nameof(AgentsChatPage)}");
            }
            else
            {
                ErrorMessage = "No se pudo iniciar sesion. Intente de nuevo.";
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }
}
