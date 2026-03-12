namespace CopilotAgent.MobileApp;

/// <summary>
/// Constantes de configuracion de la app.
/// Reemplazar los valores placeholder con los reales antes de ejecutar.
/// </summary>
public static class Constants
{
    // --- Microsoft Entra ID (Azure AD) ---
    public const string EntraClientId = "<ENTRA_APP_CLIENT_ID>";
    public const string EntraTenantId = "<ENTRA_TENANT_ID>";
    public static readonly string EntraAuthority = $"https://login.microsoftonline.com/{EntraTenantId}";
    public static readonly string[] EntraScopes = ["openid", "profile"];

    // Android redirect URI: msal{ClientId}://auth (system browser flow)
    public static readonly string RedirectUri = $"msal{EntraClientId}://auth";

    // --- Agents SDK (Copilot Studio Native App channel) ---
    public const string AgentsSdkDirectConnectUrl = "<COPILOT_STUDIO_CONNECTION_STRING>";
}
