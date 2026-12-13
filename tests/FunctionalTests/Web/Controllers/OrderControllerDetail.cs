using System.Net;
using Microsoft.eShopWeb.ApplicationCore.Constants;
using Xunit;

namespace Microsoft.eShopWeb.FunctionalTests.Web.Controllers;

[Collection("Sequential")]
public class OrderDetailOnGet : IClassFixture<TestApplication>
{
    private readonly TestApplication _factory;

    public OrderDetailOnGet(TestApplication factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ReturnsOrderGivenOwner()
    {
        var owner = _factory.CreateHttpsClient();
        await owner.LoginAsync(WebSessionHelpers.DemoUserName, AuthorizationConstants.DEFAULT_PASSWORD);
        var orderId = await owner.PlaceOrderAsync();

        var response = await owner.GetAsync($"/order/detail/{orderId}", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task ReturnsNotFoundGivenOrderOfAnotherUser()
    {
        var owner = _factory.CreateHttpsClient();
        await owner.LoginAsync(WebSessionHelpers.DemoUserName, AuthorizationConstants.DEFAULT_PASSWORD);
        var orderId = await owner.PlaceOrderAsync();

        var otherUser = _factory.CreateHttpsClient();
        var registerResponse = await otherUser.RegisterAsync($"other-{Guid.NewGuid():N}@example.com", "Another-User-Passw0rd!");
        Assert.Equal(HttpStatusCode.Redirect, registerResponse.StatusCode);

        var response = await otherUser.GetAsync($"/order/detail/{orderId}", TestContext.Current.CancellationToken);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Order not found", body);
        Assert.DoesNotContain("123 Main St.", body);
    }

    [Fact]
    public async Task ReturnsNotFoundGivenUnknownOrder()
    {
        var client = _factory.CreateHttpsClient();
        await client.LoginAsync(WebSessionHelpers.DemoUserName, AuthorizationConstants.DEFAULT_PASSWORD);

        var response = await client.GetAsync("/order/detail/999999", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ReturnsRedirectGivenAnonymousUser()
    {
        var client = _factory.CreateHttpsClient();

        var response = await client.GetAsync("/order/detail/1", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location!.OriginalString);
    }
}
