using System.Text.Json.Serialization;
using Application.Auth;
using BuildingBlocks.Http.Auth;
using BuildingBlocks.Http.ProblemDetails;
using Domain.Exceptions;
using Infrastructure.DependencyInjection;

namespace Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static void AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddInfrastructure(configuration);
        services.AddFrontCors(configuration);
        services.AddFrontRateLimiting();

        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(typeof(Application.UseCases.Auth.LoginAdminCommand).Assembly));

        services.AddBuildingBlocksJwtAuthentication(configuration);

        services.AddAuthorization(options =>
        {
            options.AddPolicy(AdminPolicies.AdminJwt, policy =>
            {
                policy.AddAuthenticationSchemes(AuthSchemes.Usuario);
                policy.RequireAuthenticatedUser();
                policy.RequireRole(AdminRoles.Admin);
            });
        });

        services.AddBuildingBlocksProblemDetails(options =>
        {
            options.Map<DomainNotFoundException>(StatusCodes.Status404NotFound, "Not Found");
            options.Map<KeyNotFoundException>(StatusCodes.Status404NotFound, "Not Found");
            options.Map<BusinessRuleException>(StatusCodes.Status409Conflict, "Conflict");
            options.Map<ArgumentException>(StatusCodes.Status400BadRequest, "Bad Request");
            options.Map<UnauthorizedAccessException>(StatusCodes.Status401Unauthorized, "Unauthorized");
            options.Map<DownstreamUnavailableException>(
                StatusCodes.Status503ServiceUnavailable,
                "Service Unavailable");
        });

        services.AddControllers(options =>
            {
                options.Filters.AddService<ProblemDetailsExceptionFilter>();
            })
            .AddJsonOptions(options =>
            {
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
            });
    }
}
