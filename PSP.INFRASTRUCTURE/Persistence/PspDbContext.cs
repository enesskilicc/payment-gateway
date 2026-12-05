using Microsoft.EntityFrameworkCore;
using PSP.APPLICATION.Abstractions;
using PSP.APPLICATION.Idempotency;
using PSP.DOMAIN.Models;
using System;
using System.Collections.Generic;
using System.Text;

namespace PSP.INFRASTRUCTURE.Persistence
{
    public class PspDbContext : DbContext , IUnitOfWork
    {
        public PspDbContext(DbContextOptions<PspDbContext> options) : base(options)
        {
          
        }

        public DbSet<Merchant> Merchants { get; set; }
        public DbSet<ApiKey> ApiKeys { get; set; }
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(PspDbContext).Assembly);
        }
    }
}
