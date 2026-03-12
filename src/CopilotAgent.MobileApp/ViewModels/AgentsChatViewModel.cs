using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CopilotAgent.MobileApp.Models;
using CopilotAgent.MobileApp.Services;

namespace CopilotAgent.MobileApp.ViewModels;

public partial class AgentsChatViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly IAgentsChatService _chatService;
    private CancellationTokenSource? _cts;

    public ObservableCollection<ChatMessage> Messages { get; } = [];

    [ObservableProperty]
    private string _messageText = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isConnecting;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string _welcomeText = "Conectando con el agente...";

    private bool _initialized;

    public AgentsChatViewModel(IAuthService authService, IAgentsChatService chatService)
    {
        _authService = authService;
        _chatService = chatService;
    }

    [RelayCommand]
    private async Task InitializeAsync()
    {
        if (_initialized || IsConnecting)
            return;

        IsConnecting = true;
        ErrorMessage = null;
        _cts = new CancellationTokenSource();

        try
        {
            var userName = _authService.UserName ?? "Usuario";
            WelcomeText = $"Conectado como {userName}";

            // Stream greeting messages from StartConversation
            await foreach (var text in _chatService.StartConversationAsync(_cts.Token))
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    Messages.Add(new ChatMessage { Text = text, IsFromUser = false });
                });
            }

            _initialized = true;
        }
        catch (OperationCanceledException)
        {
            // User left the page
        }
        catch (Exception ex)
        {
            ErrorMessage = $"Error de conexion: {ex.Message}";
        }
        finally
        {
            IsConnecting = false;
        }
    }

    [RelayCommand]
    private async Task SendMessageAsync()
    {
        var text = MessageText.Trim();
        if (string.IsNullOrEmpty(text) || IsBusy)
            return;

        IsBusy = true;
        MessageText = string.Empty;

        try
        {
            // Add user message immediately
            Messages.Add(new ChatMessage { Text = text, IsFromUser = true });

            // Stream bot responses
            await foreach (var reply in _chatService.AskQuestionAsync(text, _cts?.Token ?? default))
            {
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    Messages.Add(new ChatMessage { Text = reply, IsFromUser = false });
                });
            }
        }
        catch (OperationCanceledException)
        {
            // User left the page
        }
        catch (Exception ex)
        {
            Messages.Add(new ChatMessage { Text = $"Error: {ex.Message}", IsFromUser = false });
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SignOutAsync()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;

        await _authService.SignOutAsync();
        Messages.Clear();
        _initialized = false;

        await Shell.Current.GoToAsync($"//LoginPage");
    }
}
