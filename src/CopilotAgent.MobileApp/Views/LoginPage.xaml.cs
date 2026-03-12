using CopilotAgent.MobileApp.ViewModels;

namespace CopilotAgent.MobileApp.Views;

public partial class LoginPage : ContentPage
{
    public LoginPage(LoginViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
