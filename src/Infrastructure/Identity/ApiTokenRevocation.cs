using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;

namespace Microsoft.eShopWeb.Infrastructure.Identity;

/// <summary>
/// Lets a sign-out invalidate the API tokens (JWTs) already issued to a user.
/// Each token carries the user's token version; signing out replaces the stored version,
/// so the API rejects every token issued before it. The version lives in the Identity
/// user tokens table, which the Web app and the PublicApi share.
/// </summary>
public static class ApiTokenRevocation
{
    public const string TokenVersionClaimType = "token_version";

    private const string LoginProvider = "eShopOnWeb";
    private const string TokenName = "ApiTokenVersion";
    private const string InitialVersion = "0";

    public static async Task<string> GetApiTokenVersionAsync(this UserManager<ApplicationUser> userManager, ApplicationUser user)
    {
        return await userManager.GetAuthenticationTokenAsync(user, LoginProvider, TokenName) ?? InitialVersion;
    }

    public static Task<IdentityResult> RevokeApiTokensAsync(this UserManager<ApplicationUser> userManager, ApplicationUser user)
    {
        return userManager.SetAuthenticationTokenAsync(user, LoginProvider, TokenName, Guid.NewGuid().ToString("N"));
    }

    public static async Task<bool> IsApiTokenCurrentAsync(this UserManager<ApplicationUser> userManager, ApplicationUser user, ClaimsPrincipal principal)
    {
        var tokenVersion = principal.FindFirstValue(TokenVersionClaimType) ?? InitialVersion;
        return tokenVersion == await userManager.GetApiTokenVersionAsync(user);
    }
}
