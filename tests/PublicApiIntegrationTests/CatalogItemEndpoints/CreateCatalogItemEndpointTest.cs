using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using BlazorShared.Models;
using Microsoft.eShopWeb;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PublicApiIntegrationTests.Helpers;

namespace PublicApiIntegrationTests.AuthEndpoints;

[TestClass]
public class CreateCatalogItemEndpointTest
{
    private int _testBrandId = 1;
    private int _testTypeId = 2;
    private string _testDescription = "test description";
    private string _testName = "test name";
    private decimal _testPrice = 1.23m;


    [TestMethod]
    public async Task ReturnsForbiddenGivenNormalUserToken()
    {
        var jsonContent = GetValidNewItemJson();
        var client = HttpClientHelper.GetNormalUserClient();
        var response = await client.PostAsync("api/catalog-items", jsonContent);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }


    [TestMethod]
    public async Task ReturnsForbiddenGivenAdminUserToken()
    {
        var jsonContent = GetValidNewItemJson();
        var client = HttpClientHelper.GetAdminClient();
        var response = await client.PostAsync("api/catalog-items", jsonContent);

        Assert.AreEqual(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [TestMethod]
    public async Task ReturnsSuccessGivenValidNewItemAndProductManagerUserToken()
    {
        var jsonContent = GetValidNewItemJson();
        var client = HttpClientHelper.GetProductManagerClient();
        var response = await client.PostAsync("api/catalog-items", jsonContent);
        response.EnsureSuccessStatusCode();
        var stringResponse = await response.Content.ReadAsStringAsync();
        var model = stringResponse.FromJson<CreateCatalogItemResponse>();

        Assert.AreEqual(_testBrandId, model!.CatalogItem.CatalogBrandId);
        Assert.AreEqual(_testTypeId, model.CatalogItem.CatalogTypeId);
        Assert.AreEqual(_testDescription, model.CatalogItem.Description);
        Assert.AreEqual(_testName, model.CatalogItem.Name);
        Assert.AreEqual(_testPrice, model.CatalogItem.Price);
    }

    [TestMethod]
    [DataRow(-5.00)]
    [DataRow(0)]
    [DataRow(10000.01)]
    public async Task ReturnsBadRequestGivenInvalidPrice(double price)
    {
        var jsonContent = GetNewItemJson(name: $"invalid price {price}", price: (decimal)price);
        var client = HttpClientHelper.GetProductManagerClient();
        var response = await client.PostAsync("api/catalog-items", jsonContent);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task ReturnsBadRequestGivenMissingName()
    {
        var jsonContent = GetNewItemJson(name: "");
        var client = HttpClientHelper.GetProductManagerClient();
        var response = await client.PostAsync("api/catalog-items", jsonContent);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task ReturnsBadRequestGivenTooLongNameOrDescription()
    {
        var client = HttpClientHelper.GetProductManagerClient();

        var longName = await client.PostAsync("api/catalog-items", GetNewItemJson(name: new string('n', 51)));
        var longDescription = await client.PostAsync("api/catalog-items", GetNewItemJson(name: "long description", description: new string('d', 1001)));

        Assert.AreEqual(HttpStatusCode.BadRequest, longName.StatusCode);
        Assert.AreEqual(HttpStatusCode.BadRequest, longDescription.StatusCode);
    }

    [TestMethod]
    public async Task DoesNotStoreItemGivenNegativePrice()
    {
        var name = "negative price item";
        var client = HttpClientHelper.GetProductManagerClient();
        await client.PostAsync("api/catalog-items", GetNewItemJson(name: name, price: -1m));

        var listResponse = await client.GetAsync("api/catalog-items?pageSize=100");
        var stringResponse = await listResponse.Content.ReadAsStringAsync();

        Assert.IsFalse(stringResponse.Contains(name), "An item with a negative price must not be saved");
    }

    private StringContent GetValidNewItemJson() => GetNewItemJson();

    private StringContent GetNewItemJson(string? name = null, string? description = null, decimal? price = null)
    {
        var request = new CreateCatalogItemRequest()
        {
            CatalogBrandId = _testBrandId,
            CatalogTypeId = _testTypeId,
            Description = description ?? _testDescription,
            Name = name ?? _testName,
            Price = price ?? _testPrice
        };
        var jsonContent = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");

        return jsonContent;
    }
}
