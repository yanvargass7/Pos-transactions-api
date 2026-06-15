using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PosTransactions.Application.Interfaces;
using PosTransactions.Infrastructure.ExternalServices;
using PosTransactions.Infrastructure.Persistence;
using PosTransactions.Infrastructure.Repositories;

namespace PosTransactions.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("Connection string 'Postgres' was not configured.");

        services.AddDbContext<PosTransactionsDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<ITransactionRepository, TransactionRepository>();
        services.AddScoped<IExternalPosClient, ExternalPosMockClient>();
        services.AddSingleton<IExternalCallExecutor, ExternalCallExecutor>();

        return services;
    }
}
