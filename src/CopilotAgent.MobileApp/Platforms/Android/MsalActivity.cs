using Android.App;
using Android.Content;
using Microsoft.Identity.Client;

namespace CopilotAgent.MobileApp.Platforms.Android;

/// <summary>
/// Activity que maneja el redirect de MSAL despues de la autenticacion con Entra ID.
/// DataScheme debe ser "msal" + Client ID (sin guiones, tal cual).
/// </summary>
[Activity(Exported = true)]
[IntentFilter(
    [Intent.ActionView],
    Categories = [Intent.CategoryBrowsable, Intent.CategoryDefault],
    DataHost = "auth",
    DataScheme = $"msal{Constants.EntraClientId}")]
public class MsalActivity : BrowserTabActivity
{
}
