using System.Net;
using System.Text.RegularExpressions;
using AppsChangeLog.Data;
using AppsChangeLog.Models;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using AppEntity = AppsChangeLog.Models.Application;

namespace AppsChangeLog.Tests;

public class ApplicationSearchPageTests
{
    [Theory]
    [InlineData("/")]
    [InlineData("/Applications/My")]
    [InlineData("/Applications")]
    public async Task Pagination_links_keep_filters_and_page_size(string path)
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, path == "/Applications" ? "admin" : "vendor-a");
        await Seed(factory);
        var html = await client.GetStringAsync(path + "?SearchTerm=Catalog&CategoryId=1&PageSize=5");
        Assert.Contains("Page 1 of 3", html);
        Assert.Contains("Catalog 01", html);
        Assert.DoesNotContain("Catalog 06", html);
        Assert.DoesNotContain("Catalog private", html);
        var next = Regex.Matches(html, "href=\"([^\"]+)\"")
            .Select(m => WebUtility.HtmlDecode(m.Groups[1].Value))
            .First(url => url.Contains("page=2") && url.Contains("searchTerm=Catalog"));
        Assert.Contains("categoryId=1", next);
        Assert.Contains("pageSize=5", next);
        var second = await client.GetStringAsync(next);
        Assert.Contains("Page 2 of 3", second);
        Assert.Contains("Catalog 06", second);
        Assert.DoesNotContain("Catalog 01", second);
    }

    [Fact]
    public async Task Vendor_filter_is_hidden_and_forged_filter_cannot_leak_apps()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "vendor-a");
        await Seed(factory);
        var html = await client.GetStringAsync("/Applications/My?SearchTerm=Catalog&VendorId=2&PageSize=50");
        Assert.DoesNotContain("name=\"VendorId\"", html);
        Assert.DoesNotContain("Catalog private", html);
        Assert.DoesNotContain("Beta", html);
        Assert.Contains("Catalog 01", html);
    }

    [Fact]
    public async Task Administrator_can_combine_vendor_category_and_name_filters()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "admin");
        await Seed(factory);
        var html = await client.GetStringAsync("/Applications?SearchTerm=Catalog&VendorId=2&CategoryId=2");
        Assert.Contains("name=\"VendorId\"", html);
        Assert.Contains("Catalog private", html);
        Assert.DoesNotContain("Catalog 01", html);
    }

    [Fact]
    public async Task Invalid_and_out_of_range_pages_do_not_crash()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "vendor-a");
        await Seed(factory);
        foreach (var page in new[] { "-100", "2147483647", "not-a-number" })
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/?page=" + page)).StatusCode);
    }

    [Fact]
    public async Task Search_text_is_html_encoded_and_does_not_become_markup()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "vendor-a");
        var html = await client.GetStringAsync("/?SearchTerm=" + Uri.EscapeDataString("<script>alert('test')</script>"));
        Assert.Contains("&lt;script&gt;", html);
        Assert.DoesNotContain("<script>alert", html);
        Assert.Contains("No applications match", html);
    }

    [Fact]
    public async Task Unknown_category_shows_empty_result_and_clear_link()
    {
        using var factory = new ReleaseTestApplication();
        using var client = Client(factory, "vendor-a");
        var html = await client.GetStringAsync("/Applications/My?CategoryId=999");
        Assert.Contains("No applications match", html);
        Assert.Contains(">Clear</a>", html);
    }

    private static HttpClient Client(ReleaseTestApplication factory, string user)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add("X-Test-User", user);
        return client;
    }

    private static async Task Seed(ReleaseTestApplication factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        context.ApplicationCategories.AddRange(
            new ApplicationCategory { Id = 1, Name = "HR" },
            new ApplicationCategory { Id = 2, Name = "Banking" });
        for (int number = 1; number <= 12; number++)
            context.Applications.Add(Application(1000 + number, $"Catalog {number:00}", 1, 1));
        context.Applications.Add(Application(2000, "Catalog private", 2, 2));
        await context.SaveChangesAsync();
    }

    private static AppEntity Application(int id, string name, int vendor, int category) => new()
    {
        Id = id, Name = name, VendorId = vendor, CategoryId = category,
        CurrVersion = "1.0.0", WhatWasChanged = "Test changes", InstructionsForImport = "Run import",
        ReleaseDate = new DateTime(2026, 12, 3)
    };
}
