using Microsoft.EntityFrameworkCore;
using PosTransactions.Domain.Models;

namespace PosTransactions.Infrastructure.Persistence;

public sealed class PosTransactionsDbContext : DbContext
{
    public PosTransactionsDbContext(DbContextOptions<PosTransactionsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Transaction> Transactions => Set<Transaction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(PosTransactionsDbContext).Assembly);
    }
}
