# Local Google sign-in

1. Configure `ConnectionStrings__YuMes` and apply the migrations described in `postgresql.md`.
2. Create a Google OAuth **Web application** client. Register the exact HTTPS callback for your host. For the checked-in launch profile this is `https://localhost:54020/signin-google`.
3. Set `Authentication__Google__ClientId` and `Authentication__Google__ClientSecret` in the server environment, or set `Authentication:Google:ClientId` and `Authentication:Google:ClientSecret` via .NET user secrets for YuMes.Web in development. Never commit the secret.
4. Run the `YuMes.Web` HTTPS launch profile. Opening the workspace while signed out takes you directly to the login page. Without Google configuration, the login page explains that sign-in is unavailable.

`YuMes.Web` declares Google settings in `appsettings.Development.json` and `appsettings.Production.json`, with empty client secrets. OpenAI settings are also environment-specific. Supply secrets through user secrets in development or deployment environment variables in production. From the solution root, override them locally with the values from your Google OAuth client:

```powershell
dotnet user-secrets set "Authentication:Google:ClientId" "<your-client-id>" --project src/YuMes.Web
dotnet user-secrets set "Authentication:Google:ClientSecret" "<your-client-secret>" --project src/YuMes.Web
```

Restart the app after changing either value: the Google scheme is registered at startup only when both settings are present.

The Google handler processes the callback; never post a subject or role from a browser form. New verified Google identities become Members. This is Google-account login, not a restriction to the `gmail.com` email suffix. Disabled accounts cannot sign in, and sessions are checked against the local account on subsequent requests.

The office landing page requires an active signed-in account. **Settings → Users** (`/settings/users`) is a read-only, paginated list for Owners. No one is promoted because they signed in first. For initial setup a trusted database administrator must explicitly provision the designated Owner (or promote the intended existing Member after verifying its Google subject); then sign in again. No schema migration is needed. In deployment, serve HTTPS, configure trusted reverse-proxy forwarding if applicable, and persist/protect ASP.NET Core Data Protection keys for the host.
