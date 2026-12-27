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
        private readonly CurrentMerchant _currentMerchant;

        public PspDbContext(DbContextOptions<PspDbContext> options, CurrentMerchant currentMerchant) : base(options)
        {
            _currentMerchant = currentMerchant;
        }

        private Guid? CurrentMerchantId => _currentMerchant.Id;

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

            modelBuilder.Entity<Merchant>().HasQueryFilter(x => CurrentMerchantId == null || x.Id == CurrentMerchantId);
            modelBuilder.Entity<MerchantDetails>().HasQueryFilter(x => CurrentMerchantId == null || x.MerchantId == CurrentMerchantId);
            modelBuilder.Entity<ApiKey>().HasQueryFilter(x => CurrentMerchantId == null || x.MerchantId == CurrentMerchantId);
            modelBuilder.Entity<Payment>().HasQueryFilter(x => CurrentMerchantId == null || x.MerchantId == CurrentMerchantId);
            modelBuilder.Entity<IdempotencyRecord>().HasQueryFilter(x => CurrentMerchantId == null || x.MerchantId == CurrentMerchantId);
        }
    }
}
