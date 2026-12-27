using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using PSP.APPLICATION.Abstractions;

namespace PSP.INFRASTRUCTURE.Persistence;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PspDbContext>
{
    public PspDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PspDbContext>()
            .UseSqlServer("Server=design-time;Database=design-time")
            .Options;

        return new PspDbContext(options, new CurrentMerchant());
    }
}
