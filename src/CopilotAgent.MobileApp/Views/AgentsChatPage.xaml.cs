using CopilotAgent.MobileApp.ViewModels;

namespace CopilotAgent.MobileApp.Views;

public partial class AgentsChatPage : ContentPage
{
    private readonly AgentsChatViewModel _viewModel;

    public AgentsChatPage(AgentsChatViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.InitializeCommand.ExecuteAsync(null);
    }
}
