using Microsoft.EntityFrameworkCore;

namespace Hms.Api.Data;

public sealed class HmsDb(DbContextOptions<HmsDb> options) : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<Bill> Bills => Set<Bill>();
    public DbSet<LabReport> LabReports => Set<LabReport>();
    public DbSet<Treatment> Treatments => Set<Treatment>();
    public DbSet<MedicineCharge> Medicines => Set<MedicineCharge>();
    public DbSet<Place> Places => Set<Place>();

    protected override void ConfigureConventions(ModelConfigurationBuilder c)
    {
        // SQLite keeps no time zone, so every time is stored as UTC and read back as UTC.
        c.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    private sealed class UtcDateTimeConverter() : Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<DateTime, DateTime>(
        v => v.Kind == DateTimeKind.Utc ? v : v.ToUniversalTime(),
        v => DateTime.SpecifyKind(v, DateTimeKind.Utc));

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Employee>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.UserName).HasMaxLength(40).UseCollation("NOCASE");
            e.HasIndex(x => x.UserName).IsUnique();
            e.Property(x => x.PasswordHash).HasMaxLength(200);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
        });
        b.Entity<Patient>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Phone).HasMaxLength(20);
            e.Property(x => x.City).HasMaxLength(40);
            e.Property(x => x.Gender).HasMaxLength(1);
            e.Property(x => x.AccessCodeHash).HasMaxLength(200);
        });
        b.Entity<Visit>(e =>
        {
            e.HasIndex(x => new { x.PatientId, x.Number }).IsUnique();
            e.HasOne(x => x.Patient).WithMany(p => p.Visits).HasForeignKey(x => x.PatientId);
            e.HasOne(x => x.AdmittedBy).WithMany().HasForeignKey(x => x.AdmittedById).OnDelete(DeleteBehavior.Restrict);
            e.HasMany(x => x.Bills).WithOne().HasForeignKey(x => x.VisitId);
            e.HasMany(x => x.LabReports).WithOne().HasForeignKey(x => x.VisitId);
            e.HasMany(x => x.Treatments).WithOne().HasForeignKey(x => x.VisitId);
            e.HasMany(x => x.Medicines).WithOne().HasForeignKey(x => x.VisitId);
        });
        b.Entity<Bill>().Ignore(x => x.Total);
        b.Entity<LabReport>().Property(x => x.Notes).HasMaxLength(500);
        b.Entity<Treatment>(e =>
        {
            e.Property(x => x.Medicines).HasMaxLength(500);
            e.Property(x => x.LabTests).HasMaxLength(500);
            e.Property(x => x.Advice).HasMaxLength(500);
            e.HasOne(x => x.Doctor).WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<MedicineCharge>().Property(x => x.Description).HasMaxLength(300);
        b.Entity<Place>(e =>
        {
            e.Property(x => x.Kind).HasMaxLength(20);
            e.Property(x => x.Name).HasMaxLength(60);
            e.HasOne<Employee>().WithMany().HasForeignKey(x => x.Shift1Id).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Employee>().WithMany().HasForeignKey(x => x.Shift2Id).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<Employee>().WithMany().HasForeignKey(x => x.Shift3Id).OnDelete(DeleteBehavior.SetNull);
        });
    }
}
