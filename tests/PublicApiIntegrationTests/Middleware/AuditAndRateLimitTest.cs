using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.eShopWeb.PublicApi.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using PublicApiIntegrationTests.Helpers;

namespace PublicApiIntegrationTests.Middleware;

[TestClass]
public class AuditAndRateLimitTest
{
    [TestMethod]
    public async Task WritesAuditRecordForWriteRequest()
    {
        var logs = new CapturingLoggerProvider();
        using var application = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddLogging(logging => logging.AddProvider(logs).SetMinimumLevel(LogLevel.Information))));
        var client = application.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", ApiTokenHelper.GetProductManagerUserToken());

        var json = "{\"catalogBrandId\":1,\"catalogTypeId\":1,\"name\":\"audited\",\"description\":\"audited\",\"price\":-1}";
        var response = await client.PostAsync("api/catalog-items", new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
        var record = logs.Messages.SingleOrDefault(m => m.StartsWith("API audit:"));
        Assert.IsNotNull(record, "No audit record was written");
        StringAssert.Contains(record, "productmgr@microsoft.com");
        StringAssert.Contains(record, "POST /api/catalog-items");
        StringAssert.Contains(record, "status 400");
    }

    [TestMethod]
    public async Task WritesNoAuditRecordForReadRequest()
    {
        var logs = new CapturingLoggerProvider();
        using var application = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddLogging(logging => logging.AddProvider(logs).SetMinimumLevel(LogLevel.Information))));

        await application.CreateClient().GetAsync("api/catalog-brands");

        Assert.IsFalse(logs.Messages.Any(m => m.StartsWith("API audit:")));
    }

    [TestMethod]
    public async Task LogsFailedSignInWithoutThePassword()
    {
        var logs = new CapturingLoggerProvider();
        using var application = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddLogging(logging => logging.AddProvider(logs).SetMinimumLevel(LogLevel.Information))));

        var json = "{\"username\":\"nobody@example.com\",\"password\":\"Wrong-Passw0rd-Value\"}";
        await application.CreateClient().PostAsync("api/authenticate", new StringContent(json, Encoding.UTF8, "application/json"));

        Assert.IsTrue(logs.Messages.Any(m => m.StartsWith("API sign-in failed for nobody@example.com")));
        Assert.IsFalse(logs.Messages.Any(m => m.Contains("Wrong-Passw0rd-Value")), "A password must never reach the log");
    }

    [TestMethod]
    public async Task LimitsSignInAttemptsPerClient()
    {
        using var application = new WebApplicationFactory<Program>();
        var client = application.CreateClient();
        var json = "{\"username\":\"nobody@example.com\",\"password\":\"Wrong-Passw0rd-Value\"}";

        var statusCodes = new HttpStatusCode[ServiceCollectionExtensions.AUTH_REQUESTS_PER_MINUTE + 5];
        for (var i = 0; i < statusCodes.Length; i++)
        {
            var response = await client.PostAsync("api/authenticate", new StringContent(json, Encoding.UTF8, "application/json"));
            statusCodes[i] = response.StatusCode;
        }

        Assert.IsTrue(statusCodes.Take(ServiceCollectionExtensions.AUTH_REQUESTS_PER_MINUTE).All(s => s == HttpStatusCode.OK));
        Assert.IsTrue(statusCodes.Skip(ServiceCollectionExtensions.AUTH_REQUESTS_PER_MINUTE).All(s => s == HttpStatusCode.TooManyRequests));
    }

    [TestMethod]
    [DataRow("api/catalog-items?pageSize=100000")]
    [DataRow("api/catalog-items?pageSize=-5")]
    [DataRow("api/catalog-items?pageSize=10&pageIndex=-1")]
    public async Task RejectsOutOfRangePaging(string path)
    {
        var response = await ProgramTest.NewClient.GetAsync(path);

        Assert.AreEqual(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private sealed class CapturingLoggerProvider : ILoggerProvider
    {
        public ConcurrentQueue<string> Messages { get; } = new();

        public ILogger CreateLogger(string categoryName) => new CapturingLogger(Messages);

        public void Dispose() { }

        private sealed class CapturingLogger(ConcurrentQueue<string> messages) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
                => messages.Enqueue(formatter(state, exception));
        }
    }
}
