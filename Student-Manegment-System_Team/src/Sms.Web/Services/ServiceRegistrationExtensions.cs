using Microsoft.Extensions.DependencyInjection;

namespace Sms.Web.Services;

public static class ServiceRegistrationExtensions
{
    public static IServiceCollection AddSmsApplicationServices(this IServiceCollection services)
    {
        var serviceTypes = typeof(ServiceRegistrationExtensions).Assembly
            .GetTypes()
            .Where(type =>
                type.IsClass &&
                !type.IsAbstract &&
                type.Namespace?.StartsWith("Sms.Web.Services.", StringComparison.Ordinal) == true);

        foreach (var implementation in serviceTypes)
        {
            foreach (var contract in implementation.GetInterfaces()
                         .Where(contract => contract.Name == $"I{implementation.Name}"))
            {
                services.AddScoped(contract, implementation);
            }
        }

        return services;
    }
}
