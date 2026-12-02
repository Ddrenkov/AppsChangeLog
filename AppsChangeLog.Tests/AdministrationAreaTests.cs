using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace AppsChangeLog.Tests;

public class AdministrationAreaTests
{
    [Theory]
    [InlineData("/Administration/Vendors")]
    [InlineData("/Administration/Vendors/Create")]
    [InlineData("/Administration/Vendors/Details/1")]
    [InlineData("/Administration/Vendors/Edit/1")]
    [InlineData("/Administration/Vendors/Delete/1")]
    [InlineData("/Administration/Users")]
    [InlineData("/Administration/Users/Create")]
    [InlineData("/Administration/Categories")]
    [InlineData("/Administration/Categories/Create")]
    public async Task Administrator_can_load_area_pages(string path)
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "admin");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(path)).StatusCode);
    }

    [Theory]
    [InlineData("/Administration/Vendors")]
    [InlineData("/Administration/Users")]
    [InlineData("/Administration/Categories")]
    [InlineData("/Applications")]
    public async Task Vendor_user_is_denied_administrator_pages(string path)
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "vendor-a");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Anonymous_user_is_denied_area_pages()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/Administration/Vendors")).StatusCode);
    }

    [Fact]
    public async Task Vendor_navigation_has_my_applications_and_no_administration_links()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "vendor-a");
        var html = await client.GetStringAsync("/Applications/My");
        Assert.Contains("My applications", html);
        Assert.Contains("App 11", html);
        Assert.DoesNotContain("App 22", html);
        Assert.DoesNotContain("/Administration/Users", html);
        Assert.DoesNotContain("/Administration/Vendors", html);
    }

    [Fact]
    public async Task Area_navigation_and_application_links_use_the_correct_area()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "admin");
        var html = await client.GetStringAsync("/Administration/Vendors/Details/1");
        Assert.Contains("href=\"/Administration/Users\"", html);
        Assert.Contains("href=\"/Administration/Categories\"", html);
        Assert.Contains("href=\"/Applications/Details/11\"", html);
        Assert.Contains("action=\"/Account/Logout\"", html);
        Assert.DoesNotContain("/Administration/Applications", html);
        Assert.DoesNotContain("/Administration/Account", html);
    }

    [Theory]
    [InlineData("/Vendors")]
    [InlineData("/Users")]
    [InlineData("/Categories")]
    public async Task Old_non_area_management_routes_are_not_exposed(string path)
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "admin");
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task User_without_vendor_cannot_open_my_applications()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "unassigned");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/Applications/My")).StatusCode);
    }

    private static HttpClient Client(ReleaseTestApplication factory, string? user)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        if (user != null) client.DefaultRequestHeaders.Add("X-Test-User", user);
        return client;
    }
}
