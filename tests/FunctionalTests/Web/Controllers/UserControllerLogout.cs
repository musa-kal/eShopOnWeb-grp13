using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Text.Json;
using BlazorAdmin.Authorization;
using Microsoft.eShopWeb.ApplicationCore.Constants;
using Xunit;

namespace Microsoft.eShopWeb.FunctionalTests.Web.Controllers;

[Collection("Sequential")]
public class UserControllerLogout : IClassFixture<TestApplication>
{
    private const string AdminUserName = "admin@microsoft.com";
    private readonly TestApplication _factory;

    public UserControllerLogout(TestApplication factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task SignOutChangesTheApiTokenVersion()
    {
        var client = _factory.CreateHttpsClient();
        await client.LoginAsync(AdminUserName, AuthorizationConstants.DEFAULT_PASSWORD);
        var versionBefore = await GetTokenVersionAsync(client);

        var logoutResponse = await PostLogoutAsync(client, await GetAntiforgeryTokenAsync(client));
        var userAfterLogout = await client.GetStringAsync("/User", TestContext.Current.CancellationToken);

        await client.LoginAsync(AdminUserName, AuthorizationConstants.DEFAULT_PASSWORD);
        var versionAfter = await GetTokenVersionAsync(client);

        Assert.Equal(HttpStatusCode.OK, logoutResponse.StatusCode);
        Assert.Contains("\"isAuthenticated\":false", userAfterLogout);
        Assert.NotEqual(versionBefore, versionAfter);
    }

    [Fact]
    public async Task AnonymousSignOutIsHarmless()
    {
        var client = _factory.CreateHttpsClient();

        var response = await PostLogoutAsync(client, await GetAntiforgeryTokenAsync(client));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task SignOutWithoutAntiforgeryTokenIsRejected()
    {
        var client = _factory.CreateHttpsClient();
        await client.LoginAsync(AdminUserName, AuthorizationConstants.DEFAULT_PASSWORD);

        var response = await client.PostAsync("/User/Logout", null, TestContext.Current.CancellationToken);
        var userAfterAttempt = await client.GetStringAsync("/User", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("\"isAuthenticated\":true", userAfterAttempt);
    }

    [Fact]
    public async Task SignOutWithTokenFromAnotherBrowserIsRejected()
    {
        var attacker = _factory.CreateHttpsClient();
        var attackerToken = await GetAntiforgeryTokenAsync(attacker);
        var victim = _factory.CreateHttpsClient();
        await victim.LoginAsync(AdminUserName, AuthorizationConstants.DEFAULT_PASSWORD);

        var response = await PostLogoutAsync(victim, attackerToken);
        var userAfterAttempt = await victim.GetStringAsync("/User", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("\"isAuthenticated\":true", userAfterAttempt);
    }

    [Fact]
    public async Task SignOutWithValidAntiforgeryTokenSucceeds()
    {
        var client = _factory.CreateHttpsClient();
        await client.LoginAsync(AdminUserName, AuthorizationConstants.DEFAULT_PASSWORD);

        var tokenResponse = await client.GetAsync("/User/AntiforgeryToken", TestContext.Current.CancellationToken);
        var token = JsonDocument.Parse(await tokenResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))
            .RootElement.GetProperty("requestToken").GetString();
        var response = await PostLogoutAsync(client, token);
        var userAfterLogout = await client.GetStringAsync("/User", TestContext.Current.CancellationToken);

        Assert.True(tokenResponse.Headers.CacheControl?.NoStore, "the token response must not be cached");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("\"isAuthenticated\":false", userAfterLogout);
    }

    [Fact]
    public async Task PagesForSignedInUsersAreNotCacheable()
    {
        var client = _factory.CreateHttpsClient();
        await client.LoginAsync(AdminUserName, AuthorizationConstants.DEFAULT_PASSWORD);

        foreach (var path in new[] { "/admin", "/order/my-orders", "/User" })
        {
            var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.True(response.Headers.CacheControl?.NoStore, $"{path} must be served with Cache-Control: no-store");
        }
    }

    private static async Task<string?> GetAntiforgeryTokenAsync(HttpClient client)
    {
        var json = JsonDocument.Parse(await client.GetStringAsync("/User/AntiforgeryToken"));
        return json.RootElement.GetProperty("requestToken").GetString();
    }

    private static Task<HttpResponseMessage> PostLogoutAsync(HttpClient client, string? antiforgeryToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/User/Logout");
        request.Headers.Add(AntiforgeryTokenInfo.HeaderName, antiforgeryToken);
        return client.SendAsync(request);
    }

    private static async Task<string> GetTokenVersionAsync(HttpClient client)
    {
        var userInfo = JsonDocument.Parse(await client.GetStringAsync("/User"));
        var token = userInfo.RootElement.GetProperty("token").GetString();
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        return jwt.Claims.Single(c => c.Type == "token_version").Value;
    }
}
