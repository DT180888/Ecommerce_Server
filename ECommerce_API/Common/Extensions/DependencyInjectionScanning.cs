using System;
using System.Linq;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using MediatR;
using FluentValidation;
using ECommerce_API.Common.Behaviors;

namespace ECommerce_API.Common.Extensions
{
    [AttributeUsage(AttributeTargets.Class)]
    public class RegisterScopedAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Class)]
    public class RegisterTransientAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Class)]
    public class RegisterSingletonAttribute : Attribute { }

    public static class DependencyInjectionScanning
    {
        public static IServiceCollection AddAssemblyScannedServices(this IServiceCollection services)
        {
            var assembly = Assembly.GetExecutingAssembly();

            // Register MediatR, Behaviors, and FluentValidation
            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssembly(assembly);
                cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            });
            services.AddValidatorsFromAssembly(assembly);

            // Find all classes decorated with RegisterScopedAttribute, RegisterTransientAttribute, RegisterSingletonAttribute
            var typesToRegister = assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && (
                    t.GetCustomAttribute<RegisterScopedAttribute>() != null ||
                    t.GetCustomAttribute<RegisterTransientAttribute>() != null ||
                    t.GetCustomAttribute<RegisterSingletonAttribute>() != null
                ));

            foreach (var type in typesToRegister)
            {
                // Register service with its matching interface (e.g., EmailSender -> IEmailSender)
                // If there's no interface, register the class itself.
                var serviceInterfaces = type.GetInterfaces();
                var primaryInterface = serviceInterfaces.FirstOrDefault(i => i.Name == $"I{type.Name}") 
                                       ?? serviceInterfaces.FirstOrDefault();

                if (type.GetCustomAttribute<RegisterScopedAttribute>() != null)
                {
                    if (primaryInterface != null)
                        services.AddScoped(primaryInterface, type);
                    else
                        services.AddScoped(type);
                }
                else if (type.GetCustomAttribute<RegisterTransientAttribute>() != null)
                {
                    if (primaryInterface != null)
                        services.AddTransient(primaryInterface, type);
                    else
                        services.AddTransient(type);
                }
                else if (type.GetCustomAttribute<RegisterSingletonAttribute>() != null)
                {
                    if (primaryInterface != null)
                        services.AddSingleton(primaryInterface, type);
                    else
                        services.AddSingleton(type);
                }
            }

            return services;
        }
    }
}
