using FluentValidation;
using MealScheme.Application.Abstractions;
using MealScheme.Application.Features.Hello.GetHello;
using Microsoft.Extensions.DependencyInjection;

namespace MealScheme.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);
        services.AddScoped<IQueryHandler<GetHelloQuery, GetHelloResult>, GetHelloHandler>();
        return services;
    }
}
