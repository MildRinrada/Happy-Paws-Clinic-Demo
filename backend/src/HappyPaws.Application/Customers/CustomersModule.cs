using HappyPaws.Application.Customers.CreateCustomer;
using HappyPaws.Application.Customers.GetCustomer;
using HappyPaws.Application.Customers.SearchCustomers;
using Microsoft.Extensions.DependencyInjection;

namespace HappyPaws.Application.Customers;

/// <summary>Registers the customer register, the portal invitation, the merge, and consent.</summary>
public static class CustomersModule
{
    public static IServiceCollection AddCustomersModule(this IServiceCollection services)
    {

        services.AddScoped<SearchCustomersHandler>();
        services.AddScoped<CreateCustomerHandler>();
        services.AddScoped<GetCustomerHandler>();

        return services;
    }
}
