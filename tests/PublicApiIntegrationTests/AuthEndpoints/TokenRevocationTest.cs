using System;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.eShopWeb;
using Microsoft.eShopWeb.Infrastructure.Identity;
using Microsoft.eShopWeb.PublicApi.AuthEndpoints;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PublicApiIntegrationTests.AuthEndpoints;

[TestClass]
public class TokenRevocationTest
{
    private const string Password = "Revocation-Test-Passw0rd!";

    [TestMethod]
    public async Task RejectsTokenIssuedBeforeSignOut()
    {
        using var application = new WebApplicationFactory<Program>();
        var userName = $"revocation-{Guid.NewGuid():N}@microsoft.com";
        await CreateAdministratorAsync(application, userName);

        var client = application.CreateClient();
        var token = await AuthenticateAsync(client, userName);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var beforeSignOut = await client.GetAsync("api/users");

        // What the Web app does when the user signs out
        using (var scope = application.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var user = await userManager.FindByNameAsync(userName);
            await userManager.RevokeApiTokensAsync(user!);
        }
        var afterSignOut = await client.GetAsync("api/users");

        var newToken = await AuthenticateAsync(application.CreateClient(), userName);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", newToken);
        var afterSignInAgain = await client.GetAsync("api/users");

        Assert.AreEqual(HttpStatusCode.OK, beforeSignOut.StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, afterSignOut.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, afterSignInAgain.StatusCode);
    }

    [TestMethod]
    public async Task RejectsTokenOfDeletedUser()
    {
        using var application = new WebApplicationFactory<Program>();
        var userName = $"deleted-{Guid.NewGuid():N}@microsoft.com";
        await CreateAdministratorAsync(application, userName);

        var client = application.CreateClient();
        var token = await AuthenticateAsync(client, userName);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using (var scope = application.Services.CreateScope())
        {
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            await userManager.DeleteAsync((await userManager.FindByNameAsync(userName))!);
        }
        var response = await client.GetAsync("api/users");

        Assert.AreEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task CreateAdministratorAsync(WebApplicationFactory<Program> application, string userName)
    {
        using var scope = application.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser { UserName = userName, Email = userName };
        var created = await userManager.CreateAsync(user, Password);
        Assert.IsTrue(created.Succeeded, string.Join("; ", System.Linq.Enumerable.Select(created.Errors, e => e.Description)));
        await userManager.AddToRoleAsync(user, "Administrators");
    }

    private static async Task<string> AuthenticateAsync(HttpClient client, string userName)
    {
        var request = new AuthenticateRequest { Username = userName, Password = Password };
        var response = await client.PostAsync("api/authenticate",
            new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json"));
        response.EnsureSuccessStatusCode();
        var model = (await response.Content.ReadAsStringAsync()).FromJson<AuthenticateResponse>();
        Assert.IsTrue(model!.Result);
        return model.Token;
    }
}
