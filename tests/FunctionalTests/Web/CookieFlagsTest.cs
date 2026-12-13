using Microsoft.eShopWeb.ApplicationCore.Constants;
using Xunit;

namespace Microsoft.eShopWeb.FunctionalTests.Web;

[Collection("Sequential")]
public class CookieFlagsTest : IClassFixture<TestApplication>
{
    private readonly TestApplication _factory;

    public CookieFlagsTest(TestApplication factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task SignInCookieIsHttpOnlySecureAndSameSiteStrict()
    {
        var client = _factory.CreateHttpsClient();

        var response = await client.LoginAsync(WebSessionHelpers.DemoUserName, AuthorizationConstants.DEFAULT_PASSWORD);

        var cookie = GetSetCookie(response, "EshopIdentifier");
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AntiforgeryCookieIsHttpOnlyAndSecure()
    {
        var client = _factory.CreateHttpsClient();

        var response = await client.GetAsync("/Identity/Account/Login", TestContext.Current.CancellationToken);

        var cookie = GetSetCookie(response, ".AspNetCore.Antiforgery");
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task AnonymousBasketCookieIsHttpOnlySecureAndShortLived()
    {
        var client = _factory.CreateHttpsClient();

        var response = await client.GetAsync("/Basket", TestContext.Current.CancellationToken);

        var cookie = GetSetCookie(response, "eShop=");
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);

        var expires = cookie.Split(';').Select(p => p.Trim()).Single(p => p.StartsWith("expires=", StringComparison.OrdinalIgnoreCase));
        var expiry = DateTimeOffset.Parse(expires["expires=".Length..]);
        Assert.True(expiry < DateTimeOffset.UtcNow.AddDays(31), $"Basket cookie expires too far in the future: {expiry}");
    }

    private static string GetSetCookie(HttpResponseMessage response, string namePrefix)
    {
        Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies), "Response set no cookies");
        return Assert.Single(cookies, c => c.StartsWith(namePrefix, StringComparison.Ordinal));
    }
}
