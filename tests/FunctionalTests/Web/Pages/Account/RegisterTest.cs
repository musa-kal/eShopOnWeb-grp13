using System.Net;
using Xunit;

namespace Microsoft.eShopWeb.FunctionalTests.Web.Pages.Account;

[Collection("Sequential")]
public class RegisterTest : IClassFixture<TestApplication>
{
    private readonly TestApplication _factory;

    public RegisterTest(TestApplication factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("Ab1!xy")]
    [InlineData("Abcdef1!")]
    [InlineData("Abcdefgh1!x")]
    public async Task RejectsPasswordShorterThanTwelveCharacters(string password)
    {
        var client = _factory.CreateHttpsClient();

        var response = await client.RegisterAsync($"short-{Guid.NewGuid():N}@example.com", password);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("must be at least 12", body);
        Assert.False(response.Headers.TryGetValues("Set-Cookie", out var cookies) && cookies.Any(c => c.StartsWith("EshopIdentifier")),
            "A rejected registration must not sign the user in");
    }

    [Fact]
    public async Task AcceptsTwelveCharacterPasswordAndSignsIn()
    {
        var client = _factory.CreateHttpsClient();

        var response = await client.RegisterAsync($"long-{Guid.NewGuid():N}@example.com", "Abcdefghi1!x");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("EshopIdentifier"));
    }

    [Fact]
    public async Task RejectsEmailOfExistingAccount()
    {
        var client = _factory.CreateHttpsClient();

        var response = await client.RegisterAsync(WebSessionHelpers.DemoUserName, "Another-User-Passw0rd!");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
