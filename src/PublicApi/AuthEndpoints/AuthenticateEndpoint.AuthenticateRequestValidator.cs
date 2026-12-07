using FastEndpoints;
using FluentValidation;

namespace Microsoft.eShopWeb.PublicApi.AuthEndpoints;

public class AuthenticateRequestValidator : Validator<AuthenticateRequest>
{
    public AuthenticateRequestValidator()
    {
        RuleFor(request => request.Username).NotEmpty().MaximumLength(256);
        RuleFor(request => request.Password).NotEmpty().MaximumLength(256);
    }
}
