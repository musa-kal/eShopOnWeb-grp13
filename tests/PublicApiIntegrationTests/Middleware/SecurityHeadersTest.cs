using System.Linq;
using System.Threading.Tasks;
using Microsoft.eShopWeb.PublicApi.Middleware;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PublicApiIntegrationTests.Middleware;

[TestClass]
public class SecurityHeadersTest
{
    [TestMethod]
    [DataRow("api/catalog-brands")]
    [DataRow("api/users")]
    [DataRow("api/no-such-endpoint")]
    public async Task ResponseCarriesSecurityHeaders(string path)
    {
        var response = await ProgramTest.NewClient.GetAsync(path);

        Assert.AreEqual("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.AreEqual("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.AreEqual("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.AreEqual(SecurityHeadersMiddleware.ContentSecurityPolicy, response.Headers.GetValues("Content-Security-Policy").Single());
    }
}
