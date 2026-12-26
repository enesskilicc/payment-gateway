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
        public DbSet<PaymentAddress> PaymentAddresses { get; set; }
        public DbSet<PaymentAttempt> PaymentAttempts { get; set; }
        public DbSet<PaymentCardDetail> PaymentCardDetails { get; set; }
        public DbSet<PaymentCustomer> PaymentCustomers { get; set; }
        public DbSet<PaymentItem> PaymentItems { get; set; }
        public DbSet<Transaction> Transactions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.ApplyConfigurationsFromAssembly(typeof(PspDbContext).Assembly);
        }
    }
}
