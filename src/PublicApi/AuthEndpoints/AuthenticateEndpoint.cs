using System.Threading;
using System.Threading.Tasks;
using FastEndpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.PublicApi.Extensions;
using Microsoft.Extensions.Logging;

namespace Microsoft.eShopWeb.PublicApi.AuthEndpoints;

/// <summary>
/// Authenticates a user
/// </summary>
public class AuthenticateEndpoint(SignInManager<ApplicationUser> signInManager,
        ITokenClaimsService tokenClaimsService,
        ILogger<AuthenticateEndpoint> logger)
    : Endpoint<AuthenticateRequest, AuthenticateResponse>
{
    public override void Configure()
    {
        Post("api/authenticate");
        AllowAnonymous();
        Options(builder => builder.RequireRateLimiting(ServiceCollectionExtensions.AUTH_RATE_LIMIT_POLICY));
        Description(d =>
            d.WithSummary("Authenticates a user")
             .WithDescription("Authenticates a user")
             .WithName("auth.authenticate")
             .WithTags("AuthEndpoints"));
    }

    public override async Task<AuthenticateResponse> ExecuteAsync(AuthenticateRequest request,
        CancellationToken cancellationToken = default)
    {
        var response = new AuthenticateResponse(request.CorrelationId());

        // This doesn't count login failures towards account lockout
        // To enable password failures to trigger account lockout, set lockoutOnFailure: true
        //var result = await _signInManager.PasswordSignInAsync(Input.Email, Input.Password, Input.RememberMe, lockoutOnFailure: true);
        var result = await signInManager.PasswordSignInAsync(request.Username, request.Password, false, true);

        response.Result = result.Succeeded;
        response.IsLockedOut = result.IsLockedOut;
        response.IsNotAllowed = result.IsNotAllowed;
        response.RequiresTwoFactor = result.RequiresTwoFactor;
        response.Username = request.Username;

        // Line breaks are removed so a crafted user name cannot forge log entries
        var userNameForLog = request.Username.ReplaceLineEndings(string.Empty);
        if (result.Succeeded)
        {
            logger.LogInformation("API sign-in succeeded for {UserName} from {RemoteIp}", userNameForLog, HttpContext.Connection.RemoteIpAddress);
            response.Token = await tokenClaimsService.GetTokenAsync(request.Username);
        }
        else
        {
            logger.LogWarning("API sign-in failed for {UserName} from {RemoteIp}. Locked out: {IsLockedOut}",
                userNameForLog, HttpContext.Connection.RemoteIpAddress, result.IsLockedOut);
        }

        return response;
    }
}
