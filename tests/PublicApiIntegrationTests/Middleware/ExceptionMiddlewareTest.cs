using System;
using System.IO;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using BlazorShared.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.eShopWeb.ApplicationCore.Exceptions;
using Microsoft.eShopWeb.PublicApi.Middleware;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace PublicApiIntegrationTests.Middleware;

[TestClass]
public class ExceptionMiddlewareTest
{
    private const string InternalDetail = "Login failed for user 'appUser' on server tcp:internal-sql";

    [TestMethod]
    public async Task ReturnsGenericBodyForUnhandledException()
    {
        var (statusCode, error, body) = await InvokeAsync(new InvalidOperationException(InternalDetail));

        Assert.AreEqual((int)HttpStatusCode.InternalServerError, statusCode);
        Assert.AreEqual((int)HttpStatusCode.InternalServerError, error.StatusCode);
        StringAssert.StartsWith(error.Message, ExceptionMiddleware.GenericErrorMessage);
        Assert.IsFalse(body.Contains(InternalDetail), "The response must not contain the exception message");
        Assert.IsFalse(body.Contains(nameof(InvalidOperationException)), "The response must not contain the exception type");
    }

    [TestMethod]
    public async Task KeepsMessageOfDuplicateException()
    {
        var (statusCode, error, _) = await InvokeAsync(new DuplicateException("User already exists."));

        Assert.AreEqual((int)HttpStatusCode.Conflict, statusCode);
        Assert.AreEqual("User already exists.", error.Message);
    }

    private static async Task<(int StatusCode, ErrorDetails Error, string Body)> InvokeAsync(Exception exception)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        var middleware = new ExceptionMiddleware(_ => throw exception, NullLogger<ExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body).ReadToEndAsync();
        return (context.Response.StatusCode, JsonSerializer.Deserialize<ErrorDetails>(body)!, body);
    }
}
