using CommunityToolkit.Maui;
using CopilotAgent.MobileApp.Services;
using CopilotAgent.MobileApp.ViewModels;
using CopilotAgent.MobileApp.Views;
using Microsoft.Agents.CopilotStudio.Client;
using Microsoft.Extensions.Logging;

namespace CopilotAgent.MobileApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();

        builder
            .UseMauiApp<App>()
            .UseMauiCommunityToolkit()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

        // Services
        builder.Services.AddSingleton<IAuthService, AuthService>();

        // Agents SDK: HttpClientFactory + CopilotClient + AgentsChatService
        builder.Services.AddHttpClient("mcs");
        builder.Services.AddSingleton(sp =>
        {
            var settings = new ConnectionSettings { DirectConnectUrl = Constants.AgentsSdkDirectConnectUrl };
            var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
            var authService = sp.GetRequiredService<IAuthService>();
            var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("CopilotClient");

            return new CopilotClient(
                settings,
                httpClientFactory,
                async _ => await authService.AcquireTokenForScopesAsync(
                    ["https://api.powerplatform.com/.default"])
                    ?? throw new InvalidOperationException("Failed to acquire token for Agents SDK"),
                logger,
                "mcs");
        });
        builder.Services.AddSingleton<IAgentsChatService, AgentsChatService>();

        // ViewModels
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<AgentsChatViewModel>();

        // Pages
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<AgentsChatPage>();

        return builder.Build();
    }
}
