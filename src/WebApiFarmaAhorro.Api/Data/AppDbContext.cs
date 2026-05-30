using Microsoft.EntityFrameworkCore;
using WebApiFarmaAhorro.Api.Models;

namespace WebApiFarmaAhorro.Api.Data;

public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Doctor>(entity =>
        {
            entity.HasKey(doctor => doctor.Id);
            entity.Property(doctor => doctor.Name).HasMaxLength(100).IsRequired();
            entity.Property(doctor => doctor.Specialty).HasMaxLength(100).IsRequired();
            entity.Property(doctor => doctor.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        });

        modelBuilder.Entity<Appointment>(entity =>
        {
            entity.HasKey(appointment => appointment.Id);
            entity.Property(appointment => appointment.PatientName).HasMaxLength(100).IsRequired();
            entity.Property(appointment => appointment.Status).HasMaxLength(20).IsRequired();
            entity.Property(appointment => appointment.Notes).HasMaxLength(1000);
            entity.Property(appointment => appointment.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.HasIndex(appointment => appointment.DoctorId);
            entity.HasIndex(appointment => appointment.Status);
            entity.HasIndex(appointment => appointment.AppointmentDate);

            entity.HasOne(appointment => appointment.Doctor)
                .WithMany(doctor => doctor.Appointments)
                .HasForeignKey(appointment => appointment.DoctorId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
