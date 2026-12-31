using Application.Abstractions.Clients;
using Application.Options;
using BuildingBlocks.Http.Correlation;
using Infrastructure.Clients;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.Configure<DownstreamOptions>(configuration.GetSection(DownstreamOptions.SectionName));

        AddGatewayHttpClient<IAutenticacaoGateway, AutenticacaoGateway>(
            services,
            configuration,
            static o => o.Autenticacao);
        AddGatewayHttpClient<IAssinaturaGateway, AssinaturaGateway>(
            services,
            configuration,
            static o => o.Assinatura);
        AddGatewayHttpClient<IUploadGateway, UploadGateway>(
            services,
            configuration,
            static o => o.Upload);

        return services;
    }

    private static void AddGatewayHttpClient<TClient, TImplementation>(
        IServiceCollection services,
        IConfiguration configuration,
        Func<DownstreamOptions, ServiceEndpointOptions> select)
        where TClient : class
        where TImplementation : class, TClient
    {
        services.AddHttpClient<TClient, TImplementation>((_, client) =>
        {
            var downstream = configuration.GetSection(DownstreamOptions.SectionName).Get<DownstreamOptions>()
                ?? new DownstreamOptions();
            var endpoint = select(downstream);
            if (!string.IsNullOrWhiteSpace(endpoint.BaseUrl))
            {
                client.BaseAddress = new Uri(endpoint.BaseUrl);
            }

            var timeoutSeconds = endpoint.TimeoutSeconds <= 0 ? 5 : endpoint.TimeoutSeconds;
            client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
        }).AddCorrelationIdPropagation();
    }
}
