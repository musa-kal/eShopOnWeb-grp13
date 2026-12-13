using System.Net;
using System.Text.Json;
using Microsoft.eShopWeb.ApplicationCore.Entities.OrderAggregate;
using Microsoft.eShopWeb.ApplicationCore.Interfaces;
using Microsoft.eShopWeb.ApplicationCore.Specifications;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Microsoft.eShopWeb.FunctionalTests.Web.Pages.Account;

[Collection("Sequential")]
public class PersonalDataTest : IClassFixture<TestApplication>
{
    private const string Password = "Personal-Data-Passw0rd!";
    private const string DeletePage = "/Identity/Account/Manage/DeletePersonalData";
    private readonly TestApplication _factory;

    public PersonalDataTest(TestApplication factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task DownloadContainsOrdersAndShippingAddress()
    {
        var (client, _) = await RegisterUserWithOrderAsync();

        var deletePage = await client.GetStringAsync(DeletePage, TestContext.Current.CancellationToken);
        var form = new FormUrlEncodedContent(new List<KeyValuePair<string, string>>
        {
            new(WebPageHelpers.TokenTag, WebPageHelpers.GetRequestVerificationToken(deletePage))
        });
        var response = await client.PostAsync("/Identity/Account/Manage/DownloadPersonalData", form, TestContext.Current.CancellationToken);
        var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var order = Assert.Single(json.RootElement.GetProperty("Orders").EnumerateArray());
        Assert.Equal("123 Main St.", order.GetProperty("ShipToAddress").GetProperty("Street").GetString());
        Assert.NotEmpty(order.GetProperty("Items").EnumerateArray());
        Assert.True(json.RootElement.TryGetProperty("Basket", out _));
        Assert.True(json.RootElement.TryGetProperty("Email", out _));
    }

    [Fact]
    public async Task DeleteRemovesBasketAndBuyerDetailsOnOrders()
    {
        var (client, email) = await RegisterUserWithOrderAsync();
        // Leave something in the basket as well
        var homePage = await client.GetStringAsync("/", TestContext.Current.CancellationToken);
        await client.PostAsync("/basket/index", new FormUrlEncodedContent(new List<KeyValuePair<string, string>>
        {
            new("id", "3"),
            new(WebPageHelpers.TokenTag, WebPageHelpers.GetRequestVerificationToken(homePage))
        }), TestContext.Current.CancellationToken);
        Assert.NotEmpty(await ListAsync<Order>(new CustomerOrdersSpecification(email)));
        Assert.NotEmpty(await ListAsync<ApplicationCore.Entities.BasketAggregate.Basket>(new BasketWithItemsSpecification(email)));

        var deletePage = await client.GetStringAsync(DeletePage, TestContext.Current.CancellationToken);
        var response = await client.PostAsync(DeletePage, new FormUrlEncodedContent(new List<KeyValuePair<string, string>>
        {
            new("Input.Password", Password),
            new(WebPageHelpers.TokenTag, WebPageHelpers.GetRequestVerificationToken(deletePage))
        }), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Empty(await ListAsync<Order>(new CustomerOrdersSpecification(email)));
        Assert.Empty(await ListAsync<ApplicationCore.Entities.BasketAggregate.Basket>(new BasketWithItemsSpecification(email)));
        var anonymized = await ListAsync<Order>(new CustomerOrdersSpecification(Order.RemovedBuyerId));
        Assert.Contains(anonymized, order => order.ShipToAddress.Street == string.Empty);

        var loginAgain = await _factory.CreateHttpsClient().LoginAsync(email, Password);
        Assert.Equal(HttpStatusCode.OK, loginAgain.StatusCode);
    }

    [Fact]
    public async Task DeleteNeedsTheCurrentPassword()
    {
        var (client, email) = await RegisterUserWithOrderAsync();

        var deletePage = await client.GetStringAsync(DeletePage, TestContext.Current.CancellationToken);
        var response = await client.PostAsync(DeletePage, new FormUrlEncodedContent(new List<KeyValuePair<string, string>>
        {
            new("Input.Password", "not-the-password"),
            new(WebPageHelpers.TokenTag, WebPageHelpers.GetRequestVerificationToken(deletePage))
        }), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotEmpty(await ListAsync<Order>(new CustomerOrdersSpecification(email)));
    }

    private async Task<(HttpClient Client, string Email)> RegisterUserWithOrderAsync()
    {
        var email = $"privacy-{Guid.NewGuid():N}@example.com";
        var client = _factory.CreateHttpsClient();
        var registered = await client.RegisterAsync(email, Password);
        Assert.Equal(HttpStatusCode.Redirect, registered.StatusCode);
        await client.PlaceOrderAsync();
        return (client, email);
    }

    private async Task<List<T>> ListAsync<T>(Ardalis.Specification.ISpecification<T> specification) where T : class, IAggregateRoot
    {
        using var scope = _factory.Services.CreateScope();
        var repository = scope.ServiceProvider.GetRequiredService<IRepository<T>>();
        return await repository.ListAsync(specification, TestContext.Current.CancellationToken);
    }
}
