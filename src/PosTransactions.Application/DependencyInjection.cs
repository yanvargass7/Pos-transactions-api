using Microsoft.Extensions.DependencyInjection;
using PosTransactions.Application.Interfaces;
using PosTransactions.Application.Services;

namespace PosTransactions.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ITransactionService, TransactionService>();

        return services;
    }
}
