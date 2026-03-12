using Microsoft.Identity.Client;

namespace CopilotAgent.MobileApp.Services;

public interface IAuthService
{
    Task<AuthenticationResult?> SignInAsync();
    Task SignOutAsync();
    Task<AuthenticationResult?> AcquireTokenSilentAsync();
    Task<string?> AcquireTokenForScopesAsync(string[] scopes);
    bool IsSignedIn { get; }
    string? UserName { get; }
    string? UserId { get; }
}

public sealed class AuthService : IAuthService
{
    private readonly IPublicClientApplication _pca;
    private IAccount? _cachedAccount;

    public bool IsSignedIn => _cachedAccount is not null;
    public string? UserName => _cachedAccount?.Username;
    public string? UserId => _cachedAccount?.HomeAccountId?.Identifier;

    public AuthService()
    {
        _pca = PublicClientApplicationBuilder
            .Create(Constants.EntraClientId)
            .WithAuthority(Constants.EntraAuthority)
            .WithRedirectUri(Constants.RedirectUri)
            .WithParentActivityOrWindow(GetParentActivity)
            .Build();
    }

    public async Task<AuthenticationResult?> SignInAsync()
    {
        try
        {
            // Try silent first
            var result = await AcquireTokenSilentAsync();
            if (result is not null)
                return result;
        }
        catch (MsalClientException)
        {
            // Multiple tokens in cache — clear and retry interactively
            await SignOutAsync();
        }

        // Interactive login — embedded WebView to avoid Chrome redirect / cold-start ANR
        var interactive = await _pca.AcquireTokenInteractive(Constants.EntraScopes)
            .WithUseEmbeddedWebView(true)
            .ExecuteAsync();

        _cachedAccount = interactive.Account;
        return interactive;
    }

    public async Task SignOutAsync()
    {
        var accounts = await _pca.GetAccountsAsync();
        foreach (var account in accounts)
        {
            await _pca.RemoveAsync(account);
        }
        _cachedAccount = null;
    }

    public async Task<AuthenticationResult?> AcquireTokenSilentAsync()
    {
        var accounts = await _pca.GetAccountsAsync();
        var account = accounts.FirstOrDefault();

        if (account is null)
            return null;

        try
        {
            var result = await _pca.AcquireTokenSilent(Constants.EntraScopes, account)
                .ExecuteAsync();

            _cachedAccount = result.Account;
            return result;
        }
        catch (MsalUiRequiredException)
        {
            return null;
        }
    }

    /// <summary>
    /// Adquiere un token para scopes arbitrarios reutilizando la misma instancia MSAL.
    /// Intenta silent primero; si falla, lanza flujo interactivo (consentimiento).
    /// </summary>
    public async Task<string?> AcquireTokenForScopesAsync(string[] scopes)
    {
        var accounts = await _pca.GetAccountsAsync();
        var account = accounts.FirstOrDefault();

        try
        {
            if (account is not null)
            {
                var result = await _pca.AcquireTokenSilent(scopes, account)
                    .ExecuteAsync();
                return result.AccessToken;
            }
        }
        catch (MsalUiRequiredException)
        {
            // Fall through to interactive
        }

        var interactive = await _pca.AcquireTokenInteractive(scopes)
            .WithUseEmbeddedWebView(true)
            .ExecuteAsync();

        _cachedAccount = interactive.Account;
        return interactive.AccessToken;
    }

    /// <summary>
    /// Obtiene el Activity de Android actual para MSAL.
    /// </summary>
    private static object? GetParentActivity()
    {
        return Platform.CurrentActivity;
    }
}
