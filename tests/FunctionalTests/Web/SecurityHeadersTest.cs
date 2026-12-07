using System.Text.RegularExpressions;
using Xunit;

namespace Microsoft.eShopWeb.FunctionalTests.Web;

[Collection("Sequential")]
public class SecurityHeadersTest : IClassFixture<TestApplication>
{
    private readonly HttpClient _client;

    public SecurityHeadersTest(TestApplication factory)
    {
        _client = factory.CreateHttpsClient();
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Identity/Account/Login")]
    [InlineData("/Basket")]
    [InlineData("/css/app.css")]
    [InlineData("/no-such-page")]
    public async Task ResponseCarriesSecurityHeaders(string path)
    {
        var response = await _client.GetAsync(path, TestContext.Current.CancellationToken);

        Assert.Equal("nosniff", GetHeader(response, "X-Content-Type-Options"));
        Assert.Equal("DENY", GetHeader(response, "X-Frame-Options"));
        Assert.Equal("strict-origin-when-cross-origin", GetHeader(response, "Referrer-Policy"));
        Assert.Contains("camera=()", GetHeader(response, "Permissions-Policy"));
        Assert.False(string.IsNullOrEmpty(GetHeader(response, "Content-Security-Policy")));
    }

    [Fact]
    public async Task ContentSecurityPolicyBlocksInlineScriptFramingAndForeignOrigins()
    {
        var response = await _client.GetAsync("/", TestContext.Current.CancellationToken);

        var directives = GetHeader(response, "Content-Security-Policy")
            .Split(';', StringSplitOptions.TrimEntries)
            .ToDictionary(d => d.Split(' ')[0], d => d);

        Assert.Equal("default-src 'self'", directives["default-src"]);
        Assert.Equal("script-src 'self' 'wasm-unsafe-eval'", directives["script-src"]);
        Assert.Equal($"style-src 'self' 'unsafe-hashes' '{Microsoft.eShopWeb.Web.SecurityHeadersMiddleware.ValidationSummaryStyleHash}'", directives["style-src"]);
        Assert.Equal("object-src 'none'", directives["object-src"]);
        Assert.Equal("base-uri 'self'", directives["base-uri"]);
        Assert.Equal("form-action 'self'", directives["form-action"]);
        Assert.Equal("frame-ancestors 'none'", directives["frame-ancestors"]);
        // The admin panel must still be able to reach the API configured in baseUrls:apiBase
        Assert.Contains("https://localhost:5099", directives["connect-src"]);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/Identity/Account/Login")]
    [InlineData("/Identity/Account/Register")]
    public async Task PageLoadsScriptsAndStylesFromOwnOriginOnly(string path)
    {
        var html = await _client.GetStringAsync(path, TestContext.Current.CancellationToken);

        var externalReferences = Regex.Matches(html, @"<(script|link)\b[^>]*\b(src|href)=""(https?:)?//[^""]+""", RegexOptions.IgnoreCase);
        var inlineScripts = Regex.Matches(html, @"<script\b(?![^>]*\bsrc=)[^>]*>", RegexOptions.IgnoreCase);
        var inlineStyles = Regex.Matches(html, @"<style\b|\sstyle=", RegexOptions.IgnoreCase);

        Assert.Empty(externalReferences);
        Assert.Empty(inlineScripts);
        // The only inline style is the one the validation summary renders, which the policy allows by hash
        Assert.All(inlineStyles, style => Assert.Contains("display:none", html.Substring(style.Index, 40)));
        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
    }

    private static string GetHeader(HttpResponseMessage response, string name)
    {
        Assert.True(response.Headers.TryGetValues(name, out var values), $"Header {name} is missing");
        return Assert.Single(values);
    }
}
