using Api.Extensions;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace UnitTests.Api;

public sealed class FrontCorsExtensionsTests
{
    [Fact]
    public void NormalizeOrigins_TrimsDedupsAndDropsBlanks()
    {
        var normalized = FrontCorsExtensions.NormalizeOrigins(
        [
            " https://admin.vcosta-fiap.online ",
            "",
            "https://admin.vcosta-fiap.online"
        ]);

        Assert.Equal(["https://admin.vcosta-fiap.online"], normalized);
    }

    [Fact]
    public void NormalizeOrigins_Null_ReturnsEmpty()
    {
        Assert.Empty(FrontCorsExtensions.NormalizeOrigins(null));
    }

    [Fact]
    public async Task AddFrontCors_WithOrigins_AllowsPutAndDelete()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Cors:AllowedOrigins:0"] = "https://admin.vcosta-fiap.online"
            })
            .Build();

        services.AddFrontCors(configuration);
        using var provider = services.BuildServiceProvider();
        var cors = provider.GetRequiredService<ICorsPolicyProvider>();
        var policy = await cors.GetPolicyAsync(new DefaultHttpContext(), FrontCorsExtensions.PolicyName);

        Assert.NotNull(policy);
        Assert.Contains("https://admin.vcosta-fiap.online", policy.Origins);
        Assert.Contains("GET", policy.Methods);
        Assert.Contains("POST", policy.Methods);
        Assert.Contains("PUT", policy.Methods);
        Assert.Contains("DELETE", policy.Methods);
    }

    [Fact]
    public async Task AddFrontCors_WithoutOrigins_BuildsDenyAllPolicy()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection().Build();

        services.AddFrontCors(configuration);
        using var provider = services.BuildServiceProvider();
        var cors = provider.GetRequiredService<ICorsPolicyProvider>();
        var policy = await cors.GetPolicyAsync(new DefaultHttpContext(), FrontCorsExtensions.PolicyName);

        Assert.NotNull(policy);
        Assert.Empty(policy.Origins);
        Assert.False(policy.IsOriginAllowed("https://admin.vcosta-fiap.online"));
    }
}
