using Microsoft.EntityFrameworkCore;
using YardLedger.Domain.Billing;
using YardLedger.Domain.Electricity;
using YardLedger.Domain.Imports;
using YardLedger.Domain.Ledger;
using YardLedger.Domain.Rentals;

namespace YardLedger.Infrastructure;

public sealed class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options)
{
    public const string OneChargePerMonth = "ux_billing_charges_lease_month";
    public const string OneElectricityChargePerPeriod = "ux_electricity_charges_lease_to";
    public const string OneLinePerFingerprint = "ux_bank_lines_fingerprint";

    public DbSet<Property> Properties => Set<Property>();
    public DbSet<Unit> Units => Set<Unit>();
    public DbSet<Lease> Leases => Set<Lease>();
    public DbSet<ArrearsReminder> ArrearsReminders => Set<ArrearsReminder>();
    public DbSet<Tariff> Tariffs => Set<Tariff>();
    public DbSet<MeterReading> MeterReadings => Set<MeterReading>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<BillingCharge> BillingCharges => Set<BillingCharge>();
    public DbSet<ElectricityCharge> ElectricityCharges => Set<ElectricityCharge>();
    public DbSet<CashPayment> CashPayments => Set<CashPayment>();
    public DbSet<BankLine> BankLines => Set<BankLine>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<ArrearsReminder>(reminder =>
        {
            reminder.ToTable("arrears_reminders");
            reminder.HasKey(x => new { x.LeaseId, x.Month });
            reminder.HasOne<Lease>().WithMany()
                .HasForeignKey(x => x.LeaseId);
        });

        model.Entity<Property>(property =>
        {
            property.ToTable("properties");
            property.HasKey(x => x.Id);
            property.Property(x => x.Id).ValueGeneratedNever();
            property.Property(x => x.Name).HasMaxLength(100);
            property.Property(x => x.Address).HasMaxLength(200);
        });

        model.Entity<Unit>(unit =>
        {
            unit.ToTable("units");
            unit.HasKey(x => x.Id);
            unit.Property(x => x.Id).ValueGeneratedNever();
            unit.Property(x => x.Label).HasMaxLength(50);
            unit.HasOne<Property>().WithMany().HasForeignKey(x => x.PropertyId);
            unit.HasIndex(x => new { x.PropertyId, x.Label }).IsUnique();
        });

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
            lease.HasOne<Unit>().WithMany().HasForeignKey(x => x.UnitId);
            lease.HasIndex(x => x.PaymentReference).IsUnique();
        });

        model.Entity<Tariff>(tariff =>
        {
            tariff.ToTable("tariffs");
            tariff.HasKey(x => x.EffectiveFrom);
            tariff.Property(x => x.FirstBlockKwh).HasPrecision(10, 2);
            tariff.Property(x => x.FirstRateCents).HasPrecision(10, 2);
            tariff.Property(x => x.RestRateCents).HasPrecision(10, 2);
        });

        model.Entity<MeterReading>(reading =>
        {
            reading.ToTable("meter_readings");
            reading.HasKey(x => x.Id);
            reading.Property(x => x.Id).ValueGeneratedNever();
            reading.Property(x => x.ReadOn);
            reading.Property(x => x.Kwh).HasPrecision(12, 2);
            reading.HasOne<Unit>().WithMany().HasForeignKey(x => x.UnitId);
            reading.HasIndex(x => new { x.UnitId, x.ReadOn }).IsUnique();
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

        model.Entity<ElectricityCharge>(charge =>
        {
            charge.ToTable("electricity_charges");
            charge.HasKey(x => x.Id);
            charge.Property(x => x.Id).ValueGeneratedNever();
            charge.Property(x => x.FromDate);
            charge.Property(x => x.ToDate);
            charge.Property(x => x.Kwh).HasPrecision(12, 2);
            charge.Property(x => x.AmountCents);
            charge.HasOne<Lease>().WithMany().HasForeignKey(x => x.LeaseId);
            charge.HasOne<JournalEntry>().WithMany().HasForeignKey(x => x.JournalEntryId);
            charge.HasIndex(x => new { x.LeaseId, x.ToDate }).IsUnique()
                .HasDatabaseName(OneElectricityChargePerPeriod);
        });

        model.Entity<CashPayment>(payment =>
        {
            payment.ToTable("cash_payments");
            payment.HasKey(x => x.Id);
            payment.Property(x => x.Id).ValueGeneratedNever();
            payment.Property(x => x.Date);
            payment.Property(x => x.AmountCents);
            payment.HasOne<Lease>().WithMany().HasForeignKey(x => x.LeaseId);
            payment.HasOne<JournalEntry>().WithMany().HasForeignKey(x => x.JournalEntryId);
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
