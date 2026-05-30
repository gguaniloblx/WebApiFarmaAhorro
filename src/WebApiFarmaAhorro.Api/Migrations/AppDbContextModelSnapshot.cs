using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using WebApiFarmaAhorro.Api.Data;

#nullable disable

namespace WebApiFarmaAhorro.Api.Migrations;

[DbContext(typeof(AppDbContext))]
partial class AppDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder)
    {
        modelBuilder.HasAnnotation("ProductVersion", "7.0.20");

        modelBuilder.Entity("WebApiFarmaAhorro.Api.Models.Appointment", entity =>
        {
            entity.Property<int>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("INTEGER");

            entity.Property<DateTime>("AppointmentDate")
                .HasColumnType("TEXT");

            entity.Property<DateTime>("CreatedAt")
                .ValueGeneratedOnAdd()
                .HasColumnType("TEXT")
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property<int>("DoctorId")
                .HasColumnType("INTEGER");

            entity.Property<int>("DurationMinutes")
                .HasColumnType("INTEGER");

            entity.Property<string>("Notes")
                .HasMaxLength(1000)
                .HasColumnType("TEXT");

            entity.Property<string>("PatientName")
                .IsRequired()
                .HasMaxLength(100)
                .HasColumnType("TEXT");

            entity.Property<string>("Status")
                .IsRequired()
                .HasMaxLength(20)
                .HasColumnType("TEXT");

            entity.HasKey("Id");

            entity.HasIndex("AppointmentDate");

            entity.HasIndex("DoctorId");

            entity.HasIndex("Status");

            entity.ToTable("Appointments");
        });

        modelBuilder.Entity("WebApiFarmaAhorro.Api.Models.Doctor", entity =>
        {
            entity.Property<int>("Id")
                .ValueGeneratedOnAdd()
                .HasColumnType("INTEGER");

            entity.Property<DateTime>("CreatedAt")
                .ValueGeneratedOnAdd()
                .HasColumnType("TEXT")
                .HasDefaultValueSql("CURRENT_TIMESTAMP");

            entity.Property<bool>("IsActive")
                .HasColumnType("INTEGER");

            entity.Property<string>("Name")
                .IsRequired()
                .HasMaxLength(100)
                .HasColumnType("TEXT");

            entity.Property<string>("Specialty")
                .IsRequired()
                .HasMaxLength(100)
                .HasColumnType("TEXT");

            entity.HasKey("Id");

            entity.ToTable("Doctors");
        });

        modelBuilder.Entity("WebApiFarmaAhorro.Api.Models.Appointment", entity =>
        {
            entity.HasOne("WebApiFarmaAhorro.Api.Models.Doctor", "Doctor")
                .WithMany("Appointments")
                .HasForeignKey("DoctorId")
                .OnDelete(DeleteBehavior.Restrict)
                .IsRequired();

            entity.Navigation("Doctor");
        });

        modelBuilder.Entity("WebApiFarmaAhorro.Api.Models.Doctor", entity =>
        {
            entity.Navigation("Appointments");
        });
    }
}
