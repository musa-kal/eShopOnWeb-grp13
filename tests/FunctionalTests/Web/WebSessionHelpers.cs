using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Microsoft.eShopWeb.FunctionalTests.Web;

public static class WebSessionHelpers
{
    public const string DemoUserName = "demouser@microsoft.com";

    // HTTPS base address so the client keeps cookies that are marked Secure
    public static HttpClient CreateHttpsClient(this TestApplication factory, bool allowAutoRedirect = false)
    {
        return factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = allowAutoRedirect
        });
    }

    public static async Task<HttpResponseMessage> LoginAsync(this HttpClient client, string email, string password)
    {
        var loginPage = await client.GetStringAsync("/Identity/Account/Login");
        var form = new FormUrlEncodedContent(new List<KeyValuePair<string, string>>
        {
            new("Input.Email", email),
            new("Input.Password", password),
            new(WebPageHelpers.TokenTag, WebPageHelpers.GetRequestVerificationToken(loginPage))
        });

        return await client.PostAsync("/Identity/Account/Login", form);
    }

    public static async Task<HttpResponseMessage> RegisterAsync(this HttpClient client, string email, string password)
    {
        var registerPage = await client.GetStringAsync("/Identity/Account/Register");
        var form = new FormUrlEncodedContent(new List<KeyValuePair<string, string>>
        {
            new("Input.Email", email),
            new("Input.Password", password),
            new("Input.ConfirmPassword", password),
            new(WebPageHelpers.TokenTag, WebPageHelpers.GetRequestVerificationToken(registerPage))
        });

        return await client.PostAsync("/Identity/Account/Register", form);
    }

    /// <summary>
    /// Adds one catalog item to the signed-in user's basket, checks out and returns the new order id.
    /// </summary>
    public static async Task<int> PlaceOrderAsync(this HttpClient client)
    {
        var homePage = await client.GetStringAsync("/");
        var addToBasket = new FormUrlEncodedContent(new List<KeyValuePair<string, string>>
        {
            new("id", "2"),
            new(WebPageHelpers.TokenTag, WebPageHelpers.GetRequestVerificationToken(homePage))
        });
        await client.PostAsync("/basket/index", addToBasket);

        var checkoutPage = await client.GetStringAsync("/basket/checkout");
        var checkout = new FormUrlEncodedContent(new List<KeyValuePair<string, string>>
        {
            new("Items[0].Id", WebPageHelpers.GetId(checkoutPage)),
            new("Items[0].Quantity", "1"),
            new(WebPageHelpers.TokenTag, WebPageHelpers.GetRequestVerificationToken(checkoutPage))
        });
        await client.PostAsync("/basket/checkout", checkout);

        var myOrders = await client.GetStringAsync("/order/my-orders");
        return Regex.Matches(myOrders, @"/order/detail/(\d+)", RegexOptions.IgnoreCase)
            .Select(m => int.Parse(m.Groups[1].Value))
            .Max();
    }
}
