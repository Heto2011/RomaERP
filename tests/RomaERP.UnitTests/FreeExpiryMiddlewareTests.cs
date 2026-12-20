using Microsoft.AspNetCore.Http;
using RomaERP.API.Middleware;
using RomaERP.Domain.Tenancy;
using RomaERP.Infrastructure.Tenancy;
using Xunit;

namespace RomaERP.UnitTests;

public class FreeExpiryMiddlewareTests
{
    private sealed class FakeRegistry : ITenantRegistry
    {
        public Tenant? Tenant { get; init; }
        public Task<Tenant?> FindByCompanyCodeAsync(string companyCode, CancellationToken ct = default) => Task.FromResult(Tenant);
        public string BuildConnectionString(string databaseName) => "Server=x;Database=" + databaseName + ";";
    }

    private static async Task<(int Status, bool Reached)> CallAsync(string method, string path, DateTime? freeUntil)
    {
        var tenant = new Tenant { Id = Guid.NewGuid(), CompanyCode = "acme", DatabaseName = "RomaERP_acme", IsActive = true, FreeUntilUtc = freeUntil };
        var reached = false;
        var middleware = new TenantResolutionMiddleware(_ => { reached = true; return Task.CompletedTask; });
        var context = new DefaultHttpContext();
        context.Request.Method = method;
        context.Request.Path = path;
        context.Request.Headers["X-Company-Code"] = "acme";
        context.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(context, new FakeRegistry { Tenant = tenant }, new TenantContext());
        return (context.Response.StatusCode, reached);
    }

    [Fact]
    public async Task InsideTheFreePeriod_EverythingWorks()
    {
        var until = DateTime.UtcNow.AddDays(10);
        Assert.True((await CallAsync("POST", "/api/items", until)).Reached);
        Assert.True((await CallAsync("GET", "/api/items", until)).Reached);
    }

    [Fact]
    public async Task AfterTheFreePeriod_ItIsReadOnlyForTwoWeeks_ButLoginAndPayingStayOpen()
    {
        var until = DateTime.UtcNow.AddDays(-3);
        Assert.True((await CallAsync("GET", "/api/items", until)).Reached);                       // can still look
        var write = await CallAsync("POST", "/api/items", until);
        Assert.False(write.Reached);                                                              // cannot add or change
        Assert.Equal(403, write.Status);
        Assert.True((await CallAsync("POST", "/api/auth/login", until)).Reached);                 // can sign in
        Assert.True((await CallAsync("POST", "/api/support/tickets", until)).Reached);            // can ask for help
        Assert.True((await CallAsync("GET", "/api/my-subscription", until)).Reached);            // can see how to pay
    }

    [Fact]
    public async Task AfterTheReadOnlyWeeks_EverythingButLoginAndPayingIsLocked()
    {
        var until = DateTime.UtcNow.AddDays(-20);
        var read = await CallAsync("GET", "/api/items", until);
        Assert.False(read.Reached);
        Assert.Equal(403, read.Status);
        Assert.True((await CallAsync("POST", "/api/auth/login", until)).Reached);
        Assert.True((await CallAsync("GET", "/api/my-subscription/free-expiry", until)).Reached);
    }

    [Fact]
    public async Task ACompanyWithNoFreeEndDate_IsNeverRestricted()
    {
        Assert.True((await CallAsync("POST", "/api/items", null)).Reached);
    }
}
