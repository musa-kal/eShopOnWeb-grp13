using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PublicApiIntegrationTests;

[TestClass]
public class SwaggerExposureTest
{
    [TestMethod]
    [DataRow("swagger/index.html")]
    [DataRow("swagger/v1/swagger.json")]
    public async Task IsNotPublishedInProduction(string path)
    {
        using var application = CreateProductionApplication();
        var response = await application.CreateClient().GetAsync(path);

        Assert.AreEqual(HttpStatusCode.NotFound, response.StatusCode);
    }

    [TestMethod]
    public async Task IsPublishedInProductionWhenExplicitlyEnabled()
    {
        using var application = CreateProductionApplication(swaggerEnabled: true);
        var response = await application.CreateClient().GetAsync("swagger/v1/swagger.json");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task IsPublishedInDevelopment()
    {
        var response = await ProgramTest.NewClient.GetAsync("swagger/v1/swagger.json");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    [TestMethod]
    public async Task ApiStillAnswersInProduction()
    {
        using var application = CreateProductionApplication();
        var response = await application.CreateClient().GetAsync("api/catalog-brands");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
    }

    private static WebApplicationFactory<Program> CreateProductionApplication(bool swaggerEnabled = false)
    {
        return new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            // Production refuses to start without its own signing key
            builder.UseSetting("Authentication:Jwt:SigningKey", Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N"));
            builder.UseSetting("Swagger:Enabled", swaggerEnabled.ToString());
        });
    }
}
