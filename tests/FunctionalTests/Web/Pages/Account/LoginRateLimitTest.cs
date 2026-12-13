using System.Net;
using Microsoft.eShopWeb.Web.Configuration;
using Xunit;

namespace Microsoft.eShopWeb.FunctionalTests.Web.Pages.Account;

[Collection("Sequential")]
public class LoginRateLimitTest
{
    [Fact]
    public async Task LimitsAccountFormPostsPerClient()
    {
        // Own host, so the exhausted limit does not affect other tests
        using var factory = new TestApplication();
        var client = factory.CreateHttpsClient();
        var loginPage = await client.GetStringAsync("/Identity/Account/Login", TestContext.Current.CancellationToken);
        var token = WebPageHelpers.GetRequestVerificationToken(loginPage);

        var statusCodes = new List<HttpStatusCode>();
        for (var i = 0; i < ConfigureWebServices.ACCOUNT_POSTS_PER_MINUTE + 5; i++)
        {
            var form = new FormUrlEncodedContent(new List<KeyValuePair<string, string>>
            {
                new("Input.Email", "nobody@example.com"),
                new("Input.Password", "Wrong-Passw0rd-Value"),
                new(WebPageHelpers.TokenTag, token)
            });
            var response = await client.PostAsync("/Identity/Account/Login", form, TestContext.Current.CancellationToken);
            statusCodes.Add(response.StatusCode);
        }

        Assert.All(statusCodes.Take(ConfigureWebServices.ACCOUNT_POSTS_PER_MINUTE), status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.All(statusCodes.Skip(ConfigureWebServices.ACCOUNT_POSTS_PER_MINUTE), status => Assert.Equal(HttpStatusCode.TooManyRequests, status));
    }

    [Fact]
    public async Task DoesNotLimitOrdinaryPageViews()
    {
        using var factory = new TestApplication();
        var client = factory.CreateHttpsClient();

        for (var i = 0; i < ConfigureWebServices.ACCOUNT_POSTS_PER_MINUTE + 5; i++)
        {
            var response = await client.GetAsync("/Identity/Account/Login", TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }
}
