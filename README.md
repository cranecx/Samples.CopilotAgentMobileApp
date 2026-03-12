# Copilot Agent Mobile App

Aplicacion movil Android (.NET MAUI) que se conecta a un agente de **Microsoft Copilot Studio** usando el **Microsoft 365 Agents SDK**, con autenticacion **Microsoft Entra ID**.

A diferencia del enfoque clasico con Direct Line (que requiere un backend Token Service y polling HTTP), el Agents SDK permite una conexion directa desde el cliente con streaming via `IAsyncEnumerable`.

## Arquitectura

```
┌──────────────────────┐                          ┌─────────────────────────┐
│                      │   Entra ID token          │                         │
│  App MAUI (Android)  │─────────────────────────►│  Copilot Studio Agent   │
│                      │                          │  (Agents SDK endpoint)  │
│  - Auth (MSAL)       │◄─────────────────────────│                         │
│  - Chat UI           │   IAsyncEnumerable       │  - Topics               │
│  - Agents SDK Client │   streaming              │  - Knowledge            │
│                      │                          │  - Generative AI        │
└──────────────────────┘                          └─────────────────────────┘
         │
         ▼
┌──────────────────────┐
│  Microsoft Entra ID  │
│  (App Registration)  │
└──────────────────────┘
```

**Flujo:**

1. El usuario abre la app y se autentica con Microsoft Entra ID (MSAL).
2. El Agents SDK adquiere un token con scope `https://api.powerplatform.com/.default` (permiso `CopilotStudio.Copilots.Invoke`).
3. `CopilotClient.StartConversationAsync()` inicia la conversacion y recibe el saludo del agente via streaming.
4. `CopilotClient.AskQuestionAsync()` envia preguntas y recibe respuestas como `IAsyncEnumerable<IActivity>`.
5. No se requiere backend intermedio ni polling.

## Agents SDK vs Direct Line

| Aspecto | Direct Line (clasico) | Agents SDK (este sample) |
|---------|----------------------|--------------------------|
| Backend necesario | Si (Token Service) | No |
| Recepcion de mensajes | Polling HTTP o WebSocket | `IAsyncEnumerable` streaming |
| Autenticacion | Direct Line secret + token | Entra ID token directo |
| Paquete .NET | `Microsoft.Bot.Connector.DirectLine` | `Microsoft.Agents.CopilotStudio.Client` |
| Paquete Java/Kotlin | REST manual contra Direct Line API | `com.microsoft.agents:copilot-studio-client` (Maven) |
| Paquete JavaScript | `botframework-directlinejs` (npm) | `@microsoft/agents-copilotstudio-client` (npm) |

## Estructura del Proyecto

```
src/
└── CopilotAgent.MobileApp/           # .NET MAUI (Android)
    ├── Models/
    │   └── ChatMessage.cs             # Modelo de mensaje del chat UI
    ├── Services/
    │   ├── AuthService.cs             # MSAL + Microsoft Entra ID
    │   └── AgentsChatService.cs       # Wrapper sobre CopilotClient (Agents SDK)
    ├── ViewModels/
    │   ├── LoginViewModel.cs          # VM de login
    │   └── AgentsChatViewModel.cs     # VM de chat con streaming
    ├── Views/
    │   ├── LoginPage.xaml/.cs         # Pantalla de login
    │   └── AgentsChatPage.xaml/.cs    # Interfaz de chat
    ├── Converters/
    │   └── ChatConverters.cs          # Converters para burbujas de chat
    ├── Platforms/Android/
    │   ├── MainActivity.cs
    │   ├── MsalActivity.cs            # Redirect URI handler para MSAL
    │   └── AndroidManifest.xml
    ├── Constants.cs                   # Configuracion centralizada (placeholders)
    ├── MauiProgram.cs                 # DI + configuracion MAUI
    ├── App.xaml/.cs
    └── AppShell.xaml/.cs
```

## Prerequisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Android SDK](https://developer.android.com/studio) (API 24+)
- Workloads de MAUI: `dotnet workload install maui-android`
- Cuenta Microsoft 365 / Entra ID con permisos de administrador
- Acceso a [Copilot Studio](https://copilotstudio.microsoft.com)

## Parte 1: Configuracion de Copilot Studio

### 1.1 Crear el Agente

1. Ir a **https://copilotstudio.microsoft.com** e iniciar sesion.
2. Describir el agente en el campo de texto principal y presionar **Enter**.
3. Ajustar nombre e instrucciones en **Overview** > **Details** > **Edit**.

### 1.2 Agregar Knowledge

1. Seccion **Knowledge** > **Add knowledge**.
2. Seleccionar tipo de fuente: **Public websites**, **SharePoint**, **Dataverse**, o **Files**.

### 1.3 Configurar Autenticacion (Entra ID)

1. **Settings** (engranaje) > **Security** > **Authentication**.
2. Seleccionar **Authenticate manually**.
3. Activar **Require users to sign in**.
4. Completar:
   - **Service provider:** `Microsoft Entra ID V2 with federated credentials`
   - **Client ID:** `<Application (client) ID>` (del paso 2.1)
   - **Scopes:** `profile openid`
5. **Save**.
6. Si se eligio federated credentials: copiar **Federated credential issuer** y **Federated credential value**.

### 1.4 Obtener Connection String del Canal "Aplicacion Nativa"

1. Menu lateral > **Channels** > **Mobile app**.
2. Buscar la seccion **Native application** (Aplicacion Nativa).
3. Copiar la **Connection string** completa. Tiene el formato:
   ```
   https://<region>.api.powerplatform.com/copilotstudio/...
   ```
4. Esta cadena se usara como `AgentsSdkDirectConnectUrl` en `Constants.cs`.

### 1.5 Publicar

1. Clic en **Publish** > confirmar.
2. Esperar el banner verde de publicacion exitosa.

## Parte 2: Configuracion en Microsoft Entra ID (Azure Portal)

### 2.1 Crear App Registration

1. **https://portal.azure.com** > **App registrations** > **+ New registration**.
2. Completar:
   - **Name:** `CopilotStudio-MobileApp-Auth`
   - **Supported account types:** `Accounts in this organizational directory only`
   - **Redirect URI:** Dejar en blanco
3. **Register**.
4. Copiar **Application (client) ID** y **Directory (tenant) ID**.

### 2.2 Configurar Redirect URIs

1. **Authentication** > **+ Add a platform** > **Mobile and desktop applications**.
2. En **Custom redirect URIs**, agregar:
   ```
   msal<Application-Client-ID>://auth
   ```
3. Agregar redirect para Bot Framework:
   - **+ Add a platform** > **Web**
   - Redirect URI: `https://token.botframework.com/.auth/web/redirect`
   - Activar **Access tokens** e **ID tokens**.

### 2.3 Configurar Federated Credentials

1. **Certificates & secrets** > **Federated credentials** > **+ Add credential**.
2. Scenario: **Other issuer**.
3. Pegar los valores de Copilot Studio (paso 1.3):
   - **Issuer:** `<Federated credential issuer>`
   - **Subject identifier:** `<Federated credential value>`

### 2.4 API Permissions

1. **API permissions** > **+ Add a permission**.
2. **Microsoft Graph** > **Delegated**: seleccionar **openid**, **profile**.
3. **Power Platform API** > **Delegated**: seleccionar **CopilotStudio.Copilots.Invoke**.
4. **Grant admin consent for [tenant]**.

> El permiso `CopilotStudio.Copilots.Invoke` es necesario para que el Agents SDK pueda comunicarse con el agente. Sin este permiso, el token no tendra los claims requeridos.

## Parte 3: Configurar la App Movil

### 3.1 Actualizar Constants.cs

Editar `src/CopilotAgent.MobileApp/Constants.cs` con los valores reales:

```csharp
public static class Constants
{
    public const string EntraClientId = "<TU_APPLICATION_CLIENT_ID>";
    public const string EntraTenantId = "<TU_DIRECTORY_TENANT_ID>";

    // Connection string del canal "Aplicacion Nativa" en Copilot Studio
    public const string AgentsSdkDirectConnectUrl = "<COPILOT_STUDIO_CONNECTION_STRING>";
}
```

### 3.2 Ejecutar la App

```bash
cd src/CopilotAgent.MobileApp

# En emulador Android
dotnet build -t:Run -f net10.0-android

# O con dispositivo conectado
dotnet build -t:Run -f net10.0-android -p:AndroidAttachDebugger=true
```

## Paquetes NuGet Utilizados

| Paquete | Version | Proposito |
|---------|---------|-----------|
| `Microsoft.Agents.CopilotStudio.Client` | 1.* | Cliente del Agents SDK para Copilot Studio |
| `Microsoft.Identity.Client` | 4.* | MSAL - Autenticacion con Entra ID |
| `CommunityToolkit.Mvvm` | 8.* | MVVM source generators (ObservableProperty, RelayCommand) |
| `CommunityToolkit.Maui` | 14.* | Extensiones MAUI (converters, behaviors) |
| `Microsoft.Maui.Controls` | 10.* | Framework UI .NET MAUI |

## Implementacion en Otras Plataformas

El patron de este sample se puede replicar en cualquier plataforma que soporte el Agents SDK o REST.

### Java / Kotlin (Android nativo)

**Paquete Maven:**
```gradle
implementation("com.microsoft.agents:copilot-studio-client:<version>")
```

**Autenticacion:** Usar [MSAL for Android](https://github.com/AzureAD/microsoft-authentication-library-for-android) (`com.microsoft.identity.client:msal`).

**Flujo equivalente:**
1. Autenticar con MSAL y obtener cuenta.
2. Crear `CopilotClient` con `ConnectionSettings` y token provider.
3. Llamar `startConversationAsync()` para el saludo.
4. Llamar `askQuestionAsync(question)` para cada mensaje del usuario.
5. Iterar sobre el `Flow<Activity>` / `AsyncIterator` para recibir respuestas.

### JavaScript / TypeScript (React Native, Web)

**Paquete npm:**
```bash
npm install @microsoft/agents-copilotstudio-client
```

**Autenticacion:** Usar [`@azure/msal-browser`](https://www.npmjs.com/package/@azure/msal-browser) o [`@azure/msal-react-native`](https://github.com/AzureAD/microsoft-authentication-library-for-js).

### Swift (iOS)

**Paquete:** Usar la REST API del Agents SDK directamente o el paquete Swift cuando este disponible.

**Autenticacion:** Usar [MSAL for iOS](https://github.com/AzureAD/microsoft-authentication-library-for-objc) (`MSAL` via Swift Package Manager o CocoaPods).

### Python

**Paquete pip:**
```bash
pip install microsoft-agents-copilotstudio-client
```

## Notas Tecnicas

- **Embedded WebView:** Se usa `WithUseEmbeddedWebView(true)` en MSAL para evitar problemas de redireccion con Chrome en Android (cold-start ANR).
- **Token provider:** El `CopilotClient` recibe un `Func<string, Task<string>>` que adquiere tokens on-demand. Internamente intenta silent primero y cae a interactivo si es necesario.
- **IAsyncEnumerable:** Las respuestas del agente llegan como un stream de `IActivity`. Solo se muestran actividades de tipo `message` con texto no vacio (se ignoran `typing` y `event`).
- **HttpClientFactory:** Se registra un named client `"mcs"` para que el `CopilotClient` lo use internamente.

## Checklist de Verificacion

### Copilot Studio
- [ ] Agente creado con knowledge y topics
- [ ] Authentication > Authenticate manually > Microsoft Entra ID V2
- [ ] Require users to sign in activado
- [ ] Canal "Aplicacion Nativa" habilitado y connection string copiada
- [ ] Agente publicado

### Microsoft Entra ID
- [ ] App Registration creado (Single tenant)
- [ ] Redirect URI movil: `msal{ClientId}://auth`
- [ ] Redirect URI web: `https://token.botframework.com/.auth/web/redirect`
- [ ] Access tokens + ID tokens habilitados
- [ ] Federated credentials configurados
- [ ] API Permissions: `openid` + `profile` + `CopilotStudio.Copilots.Invoke` con admin consent

### App Movil
- [ ] `Constants.cs` con valores reales
- [ ] Compila y ejecuta en emulador o dispositivo Android
- [ ] Login exitoso con Entra ID
- [ ] Saludo del agente recibido
- [ ] Conversacion bidireccional funcionando

## Referencias

| Recurso | URL |
|---------|-----|
| Microsoft 365 Agents SDK | https://learn.microsoft.com/en-us/microsoft-365-copilot/extensibility/agents-sdk-overview |
| Agents SDK - NuGet | https://www.nuget.org/packages/Microsoft.Agents.CopilotStudio.Client |
| Agents SDK - Maven (Java) | https://central.sonatype.com/search?q=com.microsoft.agents |
| Agents SDK - npm (JS) | https://www.npmjs.com/package/@microsoft/agents-copilotstudio-client |
| Configure authentication with Entra ID | https://learn.microsoft.com/en-us/microsoft-copilot-studio/configuration-authentication-azure-ad |
| MSAL for .NET MAUI | https://learn.microsoft.com/en-us/entra/msal/dotnet/acquiring-tokens/desktop-mobile/mobile-applications |
| MSAL for Android (Java/Kotlin) | https://github.com/AzureAD/microsoft-authentication-library-for-android |
| MSAL for iOS (Swift) | https://github.com/AzureAD/microsoft-authentication-library-for-objc |
| MSAL for JavaScript | https://github.com/AzureAD/microsoft-authentication-library-for-js |
| .NET MAUI documentation | https://learn.microsoft.com/en-us/dotnet/maui/ |
