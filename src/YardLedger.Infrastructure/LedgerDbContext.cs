using Microsoft.EntityFrameworkCore;
using YardLedger.Domain.Billing;
using YardLedger.Domain.Ledger;
using YardLedger.Domain.Rentals;

namespace YardLedger.Infrastructure;

public sealed class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options)
{
    public const string OneChargePerMonth = "ux_billing_charges_lease_month";

    public DbSet<Lease> Leases => Set<Lease>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<BillingCharge> BillingCharges => Set<BillingCharge>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Lease>(lease =>
        {
            lease.ToTable("leases");
            lease.HasKey(x => x.Id);
            lease.Property(x => x.Id).ValueGeneratedNever();
            lease.Property(x => x.StartDate);
            lease.Property(x => x.EndDate);
            lease.Property(x => x.RentCents);
            lease.Property(x => x.DepositCents);
        });

        model.Entity<JournalEntry>(entry =>
        {
            entry.ToTable("journal_entries");
            entry.HasKey(x => x.Id);
            entry.Property(x => x.Id).ValueGeneratedNever();
            entry.Property(x => x.Date);
            entry.Property(x => x.Description).HasMaxLength(200);
            entry.HasMany(x => x.Lines).WithOne().HasForeignKey("JournalEntryId").IsRequired();
        });

        model.Entity<JournalLine>(line =>
        {
            line.ToTable("journal_lines");
            line.Property<long>("Id");
            line.HasKey("Id");
            line.Property(x => x.Account).HasConversion<string>().HasMaxLength(30);
            line.Property(x => x.AmountCents);
            line.Property(x => x.LeaseId);
            line.HasOne<Lease>().WithMany().HasForeignKey(x => x.LeaseId);
        });

        model.Entity<BillingCharge>(charge =>
        {
            charge.ToTable("billing_charges");
            charge.HasKey(x => x.Id);
            charge.Property(x => x.Id).ValueGeneratedNever();
            charge.Property(x => x.Month);
            charge.Property(x => x.AmountCents);
            charge.HasOne<Lease>().WithMany().HasForeignKey(x => x.LeaseId);
            charge.HasOne<JournalEntry>().WithMany().HasForeignKey(x => x.JournalEntryId);
            charge.HasIndex(x => new { x.LeaseId, x.Month }).IsUnique().HasDatabaseName(OneChargePerMonth);
        });
    }
}
