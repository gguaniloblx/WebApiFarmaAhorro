using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WebApiFarmaAhorro.Api.Data;
using WebApiFarmaAhorro.Api.Models;

namespace WebApiFarmaAhorro.Api.Tests;

public abstract class ControllerTestBase
{
    protected static async Task<AppDbContext> CreateDbContextAsync(SqliteConnection connection)
    {
        await connection.OpenAsync();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var dbContext = new AppDbContext(options);
        await dbContext.Database.EnsureCreatedAsync();

        return dbContext;
    }

    protected static async Task<Doctor> CreateDoctorAsync(
        AppDbContext dbContext,
        bool isActive = true,
        string name = "Test Doctor")
    {
        var doctor = new Doctor
        {
            Name = name,
            Specialty = "General Medicine",
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Doctors.Add(doctor);
        await dbContext.SaveChangesAsync();

        return doctor;
    }

    protected static async Task<Appointment> CreateAppointmentAsync(
        AppDbContext dbContext,
        int doctorId,
        DateTime appointmentDate,
        int durationMinutes = 60,
        string status = AppointmentStatuses.Scheduled)
    {
        var appointment = new Appointment
        {
            DoctorId = doctorId,
            PatientName = "Test Patient",
            AppointmentDate = appointmentDate,
            DurationMinutes = durationMinutes,
            Status = status,
            CreatedAt = DateTime.UtcNow
        };

        dbContext.Appointments.Add(appointment);
        await dbContext.SaveChangesAsync();

        return appointment;
    }
}
