using Microsoft.EntityFrameworkCore;
using YardLedger.Domain.Billing;
using YardLedger.Domain.Imports;
using YardLedger.Domain.Ledger;
using YardLedger.Domain.Rentals;

namespace YardLedger.Infrastructure;

public sealed class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options)
{
    public const string OneChargePerMonth = "ux_billing_charges_lease_month";
    public const string OneLinePerFingerprint = "ux_bank_lines_fingerprint";

    public DbSet<Lease> Leases => Set<Lease>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<BillingCharge> BillingCharges => Set<BillingCharge>();
    public DbSet<BankLine> BankLines => Set<BankLine>();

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
            lease.Property(x => x.PaymentReference).HasMaxLength(30);
            lease.HasIndex(x => x.PaymentReference).IsUnique();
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

        model.Entity<BankLine>(line =>
        {
            line.ToTable("bank_lines");
            line.HasKey(x => x.Id);
            line.Property(x => x.Id).ValueGeneratedNever();
            line.Property(x => x.Fingerprint).HasMaxLength(64);
            line.Property(x => x.Date);
            line.Property(x => x.Description).HasMaxLength(200);
            line.Property(x => x.AmountCents);
            line.HasOne<Lease>().WithMany().HasForeignKey(x => x.LeaseId);
            line.HasOne<JournalEntry>().WithMany().HasForeignKey(x => x.JournalEntryId);
            line.HasIndex(x => x.Fingerprint).IsUnique().HasDatabaseName(OneLinePerFingerprint);
        });
    }
}
