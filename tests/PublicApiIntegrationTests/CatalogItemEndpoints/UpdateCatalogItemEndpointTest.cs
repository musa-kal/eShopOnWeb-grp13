using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PublicApiIntegrationTests.Helpers;

namespace PublicApiIntegrationTests.CatalogItemEndpoints;

[TestClass]
public class UpdateCatalogItemEndpointTest
{
    [TestMethod]
    public async Task ReturnsSuccessGivenValidChangesAndProductManagerUserToken()
    {
        var client = HttpClientHelper.GetProductManagerClient();
        var response = await client.PutAsync("api/catalog-items", GetItemJson(price: 15.50m));

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    [DataRow(-1.00)]
    [DataRow(0)]
    public async Task ReturnsBadRequestGivenInvalidPrice(double price)
    {
        var client = HttpClientHelper.GetProductManagerClient();
        var response = await client.PutAsync("api/catalog-items", GetItemJson(price: (decimal)price));

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [TestMethod]
    public async Task ReturnsBadRequestGivenMissingDescription()
    {
        var client = HttpClientHelper.GetProductManagerClient();
        var response = await client.PutAsync("api/catalog-items", GetItemJson(description: ""));

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static StringContent GetItemJson(decimal price = 10m, string description = "Updated description")
    {
        var request = new
        {
            Id = 3,
            CatalogBrandId = 2,
            CatalogTypeId = 2,
            Name = "Prism White T-Shirt",
            Description = description,
            Price = price
        };

        return new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
    }
}
