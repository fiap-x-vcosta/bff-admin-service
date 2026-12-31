using Application.Abstractions.Clients;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace IntegrationTests.Infrastructure;

public sealed class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    public FakeAutenticacaoGateway Autenticacao { get; } = new();

    public FakeAssinaturaGateway Assinatura { get; } = new();

    public CustomWebApplicationFactory()
    {
        Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Testing");
        Environment.SetEnvironmentVariable("Jwt__DefaultScheme", "Usuario");
        Environment.SetEnvironmentVariable("Jwt__Schemes__Usuario__Issuer", "autenticacao-service");
        Environment.SetEnvironmentVariable("Jwt__Schemes__Usuario__Audience", "fiap-x");
        Environment.SetEnvironmentVariable("Jwt__Schemes__Usuario__RequireHttpsMetadata", "false");
        Environment.SetEnvironmentVariable("Jwt__Schemes__Usuario__PublicKeyPem", TestJwt.PublicKeyPem);
        Environment.SetEnvironmentVariable("ServiceAuth__Key", "integration-service-auth-key");
        Environment.SetEnvironmentVariable("Downstream__Autenticacao__BaseUrl", "http://localhost:8081");
        Environment.SetEnvironmentVariable("Downstream__Assinatura__BaseUrl", "http://localhost:8088");
        Environment.SetEnvironmentVariable("Downstream__Upload__BaseUrl", "http://localhost:8082");
        Environment.SetEnvironmentVariable("Cors__AllowedOrigins__0", "https://admin.vcosta-fiap.online");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IAutenticacaoGateway>();
            services.RemoveAll<IAssinaturaGateway>();
            services.RemoveAll<IUploadGateway>();
            services.AddSingleton<IAutenticacaoGateway>(Autenticacao);
            services.AddSingleton<IAssinaturaGateway>(Assinatura);
            services.AddSingleton<IUploadGateway>(new FakeUploadGateway());
        });
    }
}

[CollectionDefinition(nameof(IntegrationFixture))]
public sealed class IntegrationFixture : ICollectionFixture<CustomWebApplicationFactory>;
