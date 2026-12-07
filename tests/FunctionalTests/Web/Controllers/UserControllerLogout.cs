using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Text.Json;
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

        var logoutResponse = await client.PostAsync("/User/Logout", null, TestContext.Current.CancellationToken);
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

        var response = await client.PostAsync("/User/Logout", null, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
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

    private static async Task<string> GetTokenVersionAsync(HttpClient client)
    {
        var userInfo = JsonDocument.Parse(await client.GetStringAsync("/User"));
        var token = userInfo.RootElement.GetProperty("token").GetString();
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token);
        return jwt.Claims.Single(c => c.Type == "token_version").Value;
    }
}
