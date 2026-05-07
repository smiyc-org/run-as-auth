using Microsoft.Identity.Client;
using RunAsAuth.Shared.Models;

namespace RunAsAuth.AuthUI;

public class MsalHelper
{
    private readonly IPublicClientApplication _app;

    public MsalHelper(AppSettings settings)
    {
        _app = PublicClientApplicationBuilder
            .Create(settings.ClientId)
            .WithAuthority(AzureCloudInstance.AzurePublic, settings.TenantId)
            .WithDefaultRedirectUri()
            .Build();
    }

    /// <summary>
    /// Performs interactive authentication and returns the token result,
    /// or throws if the user cancels or auth fails.
    /// </summary>
    public async Task<AuthenticationResult> AcquireTokenInteractiveAsync(
        string? loginHint,
        CancellationToken ct)
    {
        var scopes = new[] { "openid", "profile", "email" };

        var builder = _app.AcquireTokenInteractive(scopes)
            .WithPrompt(Prompt.ForceLogin); // No silent SSO — always re-authenticate

        if (!string.IsNullOrEmpty(loginHint))
            builder = builder.WithLoginHint(loginHint);

        return await builder.ExecuteAsync(ct);
    }
}
