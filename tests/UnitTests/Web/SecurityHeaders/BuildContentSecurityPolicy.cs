using Microsoft.eShopWeb.Web;
using Xunit;

namespace Microsoft.eShopWeb.UnitTests.Web.SecurityHeaders;

public class BuildContentSecurityPolicy
{
    [Fact]
    public void AllowsConnectionsToTheApiOrigin()
    {
        var policy = SecurityHeadersMiddleware.BuildContentSecurityPolicy("https://api.example.com/api/", isDevelopment: false);

        Assert.Contains("connect-src 'self' https://api.example.com;", policy);
    }

    [Fact]
    public void DoesNotAllowInlineOrEvaluatedScript()
    {
        var policy = SecurityHeadersMiddleware.BuildContentSecurityPolicy("https://api.example.com/api/", isDevelopment: false);

        var scriptDirective = policy.Split(';', StringSplitOptions.TrimEntries).Single(d => d.StartsWith("script-src"));
        Assert.DoesNotContain("'unsafe-inline'", scriptDirective);
        Assert.DoesNotContain("'unsafe-eval'", scriptDirective);
        Assert.DoesNotContain("*", scriptDirective);
    }

    [Fact]
    public void AllowsInlineStyleAttributesOnlyWhenAsked()
    {
        var standard = SecurityHeadersMiddleware.BuildContentSecurityPolicy(null, isDevelopment: false);
        var admin = SecurityHeadersMiddleware.BuildContentSecurityPolicy(null, isDevelopment: false, allowInlineStyleAttributes: true);

        Assert.DoesNotContain("'unsafe-inline'", standard);
        Assert.Contains($"style-src 'self' 'unsafe-hashes' '{SecurityHeadersMiddleware.ValidationSummaryStyleHash}'", standard);
        Assert.Contains("style-src 'self'; style-src-attr 'unsafe-inline'", admin);
    }

    [Fact]
    public void StyleHashMatchesTheValidationSummaryAttribute()
    {
        var hash = Convert.ToBase64String(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("display:none")));

        Assert.Equal(SecurityHeadersMiddleware.ValidationSummaryStyleHash, $"sha256-{hash}");
    }

    [Fact]
    public void AllowsWebSocketsOnlyInDevelopment()
    {
        var production = SecurityHeadersMiddleware.BuildContentSecurityPolicy(null, isDevelopment: false);
        var development = SecurityHeadersMiddleware.BuildContentSecurityPolicy(null, isDevelopment: true);

        Assert.DoesNotContain("ws:", production);
        Assert.Contains("ws: wss:", development);
    }
}
