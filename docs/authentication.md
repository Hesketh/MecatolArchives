# Authentication

Anybody can view the site, apart from the pictures added to games. Seeing those, or making changes, needs a Microsoft Entra ID (Azure AD) account with the `Admin` role.

- The **website** sends people to Microsoft to log in. The browser only receives a session cookie, access tokens stay on the server.
- The **API** only accepts tokens issued by your tenant for the API, and every change requires the `Admin` role.

There are two app registrations, one for each. Use a separate pair for each environment (for example `Mecatol Archives API (Local)` and `Mecatol Archives API (Live)`), so that a local secret can never be used on the live site.

## 1. Register the API

In the [Entra admin centre](https://entra.microsoft.com) open **App registrations > New registration**.

1. Name it `Mecatol Archives API (Local)`, choose **Accounts in this organizational directory only**, leave the redirect URI empty and select **Register**.
2. Copy the **Application (client) ID** and **Directory (tenant) ID** from the overview page.
3. Under **Expose an API**:
   - Next to **Application ID URI** select **Add** and save the suggested `api://<client id>`.
   - Select **Add a scope**. Name it `access_as_user`, let **Admins and users** consent, fill in the display names and save.
4. Under **App roles** select **Create app role**. Set the display name to `Admin`, the allowed member types to **Both**, the value to `Admin` (this must match exactly) and save.

## 2. Register the website

1. Create another registration named `Mecatol Archives Website (Local)`, again for this directory only.
2. For the redirect URI choose **Web** and enter `https://localhost:7019/signin-oidc`.
3. Copy the **Application (client) ID**.
4. Under **Authentication** add a second redirect URI, `https://localhost:7019/signout-callback-oidc`. The implicit grant options are not needed.
5. Under **Certificates & secrets** create a client secret and copy its **Value** straight away, as it is only shown once. Make a note of when it expires, logins will stop working then.
6. Under **API permissions** select **Add a permission > My APIs > Mecatol Archives API (Local)**, choose **Delegated permissions**, tick `access_as_user` and add it. You can select **Grant admin consent** so that nobody is asked to approve it.

## 3. Choose the admins

Open **Enterprise applications > Mecatol Archives API (Local) > Users and groups > Add user/group**, pick a person and give them the `Admin` role.

This is done on the **API**, not the website. Somebody outside of your tenant has to be invited as a guest first. Role changes apply the next time the person logs in.

## 4. Settings for local development

Run these from the root of the repository. User secrets are kept in your user profile, outside of the repository, and are only read in the `Development` environment.

```powershell
dotnet user-secrets set "AzureAd:TenantId" "<tenant id>" --project API
dotnet user-secrets set "AzureAd:ClientId" "<API client id>" --project API

dotnet user-secrets set "AzureAd:TenantId" "<tenant id>" --project Website
dotnet user-secrets set "AzureAd:ClientId" "<website client id>" --project Website
dotnet user-secrets set "AzureAd:ClientSecret" "<website client secret>" --project Website
dotnet user-secrets set "APIScope" "api://<API client id>/access_as_user" --project Website
```

Then start both, each in its own terminal. The website must use the `https` profile, as the login cookies are not sent over HTTP.

```powershell
dotnet run --project API --launch-profile http
```

```powershell
dotnet run --project Website --launch-profile https
```

Open https://localhost:7019. If the browser does not trust the certificate, run `dotnet dev-certs https --trust`.

## Other environments

The same settings can come from any .NET configuration source. Later sources replace earlier ones:

1. `appsettings.json`
2. `appsettings.{ASPNETCORE_ENVIRONMENT}.json`
3. User secrets (`Development` only)
4. Environment variables, using `__` in place of `:`

| Setting | Environment variable | Used by | Secret |
| --- | --- | --- | --- |
| `AzureAd:TenantId` | `AzureAd__TenantId` | API, Website | No |
| `AzureAd:ClientId` | `AzureAd__ClientId` | API, Website (different values) | No |
| `AzureAd:ClientSecret` | `AzureAd__ClientSecret` | Website | **Yes** |
| `APIScope` | `APIScope` | Website | No |
| `APIUrl` | `APIUrl` | Website | No |

The IDs can be committed in an `appsettings.{Environment}.json`. Never commit the client secret. Set it as an environment variable or through your host's secret store. A certificate or managed identity can be used in place of a secret with `AzureAd:ClientCredentials`, see the [Microsoft.Identity.Web documentation](https://learn.microsoft.com/entra/identity-platform/microsoft-identity-web).

Neither application will start if a required setting is missing, and the error names the missing settings.

When hosting the site:

- It must be served over HTTPS, with `https://<host>/signin-oidc` and `https://<host>/signout-callback-oidc` as its redirect URIs.
- If a reverse proxy handles HTTPS, set `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` on the website. Otherwise it gives Microsoft an `http://` redirect URI and the login is refused. Only do this when the site can't be reached except through the proxy.
- Use HTTPS for `APIUrl` unless the API is on the same machine or private network, as access tokens are sent to it.
- Tokens are held in memory, so people need to log in again after the website restarts.

## Other applications

Applications that make changes through the API need their own registration. In its **API permissions** add the `Admin` role as an **Application permission** of the API and grant admin consent. It can then request a token with the scope `api://<API client id>/.default` and send it as `Authorization: Bearer <token>`.
