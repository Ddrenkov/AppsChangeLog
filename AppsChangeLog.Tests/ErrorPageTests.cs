using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace AppsChangeLog.Tests;

public class ErrorPageTests
{
    [Theory]
    [InlineData("/missing-page")]
    [InlineData("/Administration/Missing/Index")]
    [InlineData("/Applications/Details/99999")]
    [InlineData("/Applications/Details/not-an-id")]
    [InlineData("/Releases/Details/99999")]
    [InlineData("/ReleaseChanges/Edit/99999")]
    public async Task Missing_routes_and_records_show_custom_404_without_redirect(string path)
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "admin");
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Contains("404 - Page not found", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Anonymous_missing_route_can_show_error_page_without_login_loop()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory);
        var response = await client.GetAsync("/missing-page");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Go to login", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Foreign_and_missing_release_have_the_same_public_error_page()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "vendor-a");
        var foreign = await client.GetAsync("/Releases/Details/202");
        var missing = await client.GetAsync("/Releases/Details/99999");
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Equal(await missing.Content.ReadAsStringAsync(), await foreign.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Forbidden_management_route_keeps_403_status()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "vendor-a");
        var response = await client.GetAsync("/Administration/Vendors");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("403 - Request could not be completed", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Missing_antiforgery_token_keeps_400_and_does_not_delete()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "admin");
        var response = await client.PostAsync("/Applications/Delete/11", new FormUrlEncodedContent(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("400 - Request could not be completed", await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Applications/Details/11")).StatusCode);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    public async Task Unhandled_exception_returns_500_without_exception_details(string method)
    {
        using var original = new ReleaseTestApplication();
        using var factory = original.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
            services.AddControllersWithViews().AddApplicationPart(typeof(TestFailureController).Assembly)));
        using var client = Client(factory);
        var response = await client.SendAsync(new HttpRequestMessage(new HttpMethod(method), "/__tests/failure"));
        var html = await response.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("500 - Something went wrong", html);
        Assert.Contains("Request ID:", html);
        Assert.DoesNotContain("private-database-password", html);
        Assert.DoesNotContain("InvalidOperationException", html);
        Assert.DoesNotContain("Development Mode", html);
        Assert.Contains("no-store", response.Headers.CacheControl!.ToString());
    }

    private static HttpClient Client(WebApplicationFactory<Program> factory, string? user = null)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        if (user != null) client.DefaultRequestHeaders.Add("X-Test-User", user);
        return client;
    }
}

// Added to MVC only by the exception-handler tests.
[AllowAnonymous]
[Route("__tests/failure")]
public class TestFailureController : Controller
{
    public IActionResult Index() => throw new InvalidOperationException("private-database-password");
}
