using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using WebApiFarmaAhorro.Api.Contracts;
using WebApiFarmaAhorro.Api.Controllers;
using WebApiFarmaAhorro.Api.Models;

namespace WebApiFarmaAhorro.Api.Tests;

public sealed class AppointmentsControllerTests : ControllerTestBase
{
    [Fact]
    public async Task Create_ReturnsConflict_WhenDoctorIsInactive()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await using var dbContext = await CreateDbContextAsync(connection);
        var inactiveDoctor = await CreateDoctorAsync(dbContext, isActive: false);
        var controller = new AppointmentsController(dbContext);

        var result = await controller.Create(new CreateAppointmentRequest
        {
            DoctorId = inactiveDoctor.Id,
            PatientName = "Inactive Doctor Patient",
            AppointmentDate = DateTime.UtcNow.AddDays(1),
            DurationMinutes = 30,
            Status = AppointmentStatuses.Scheduled
        }, CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal("Inactive doctor", problem.Title);
        Assert.Equal(409, problem.Status);
    }

    [Fact]
    public async Task Create_ReturnsConflict_WhenAppointmentOverlapsActiveAppointment()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await using var dbContext = await CreateDbContextAsync(connection);
        var doctor = await CreateDoctorAsync(dbContext);
        var start = DateTime.UtcNow.AddDays(1);
        await CreateAppointmentAsync(dbContext, doctor.Id, start, durationMinutes: 60);
        var controller = new AppointmentsController(dbContext);

        var result = await controller.Create(new CreateAppointmentRequest
        {
            DoctorId = doctor.Id,
            PatientName = "Overlap Patient",
            AppointmentDate = start.AddMinutes(30),
            DurationMinutes = 60,
            Status = AppointmentStatuses.Scheduled
        }, CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal("Appointment overlap", problem.Title);
        Assert.Equal(409, problem.Status);
    }

    [Fact]
    public async Task Create_AllowsAppointment_WhenExistingAppointmentIsCancelled()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await using var dbContext = await CreateDbContextAsync(connection);
        var doctor = await CreateDoctorAsync(dbContext);
        var start = DateTime.UtcNow.AddDays(1);
        await CreateAppointmentAsync(dbContext, doctor.Id, start, durationMinutes: 60, status: AppointmentStatuses.Cancelled);
        var controller = new AppointmentsController(dbContext);

        var result = await controller.Create(new CreateAppointmentRequest
        {
            DoctorId = doctor.Id,
            PatientName = "Available Slot Patient",
            AppointmentDate = start.AddMinutes(15),
            DurationMinutes = 30,
            Status = AppointmentStatuses.Scheduled
        }, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<AppointmentResponse>(created.Value);
        Assert.Equal(AppointmentStatuses.Scheduled, response.Status);
        Assert.Equal(doctor.Id, response.DoctorId);
    }

    [Fact]
    public async Task Update_ReturnsConflict_WhenAppointmentIsCompleted()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await using var dbContext = await CreateDbContextAsync(connection);
        var doctor = await CreateDoctorAsync(dbContext);
        var completed = await CreateAppointmentAsync(
            dbContext,
            doctor.Id,
            DateTime.UtcNow.AddDays(1),
            status: AppointmentStatuses.Completed);
        var controller = new AppointmentsController(dbContext);

        var result = await controller.Update(completed.Id, new UpdateAppointmentRequest
        {
            DoctorId = doctor.Id,
            PatientName = "Updated Patient",
            AppointmentDate = DateTime.UtcNow.AddDays(2),
            DurationMinutes = 30,
            Status = AppointmentStatuses.Scheduled
        }, CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(result.Result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal("Completed appointment", problem.Title);
        Assert.Equal(409, problem.Status);
    }

    [Fact]
    public async Task GetAll_AppliesFiltersSortingAndMaxPageSize()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await using var dbContext = await CreateDbContextAsync(connection);
        var doctor = await CreateDoctorAsync(dbContext);
        var otherDoctor = await CreateDoctorAsync(dbContext, name: "Other Doctor");
        var firstDate = DateTime.UtcNow.AddDays(1);
        var secondDate = DateTime.UtcNow.AddDays(2);

        await CreateAppointmentAsync(dbContext, doctor.Id, secondDate, status: AppointmentStatuses.Scheduled);
        await CreateAppointmentAsync(dbContext, doctor.Id, firstDate, status: AppointmentStatuses.Scheduled);
        await CreateAppointmentAsync(dbContext, otherDoctor.Id, firstDate, status: AppointmentStatuses.Scheduled);
        await CreateAppointmentAsync(dbContext, doctor.Id, firstDate.AddHours(4), status: AppointmentStatuses.Cancelled);

        var controller = new AppointmentsController(dbContext);

        var result = await controller.GetAll(new AppointmentQueryParameters
        {
            DoctorId = doctor.Id,
            Status = AppointmentStatuses.Scheduled,
            Page = 1,
            PageSize = 100,
            SortBy = "appointmentDate",
            SortOrder = "asc"
        }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<PagedResponse<AppointmentResponse>>(ok.Value);

        Assert.Equal(2, response.Total);
        Assert.Equal(1, response.Page);
        Assert.Equal(50, response.PageSize);
        Assert.Equal(2, response.Data.Count);
        Assert.All(response.Data, item =>
        {
            Assert.Equal(doctor.Id, item.DoctorId);
            Assert.Equal(AppointmentStatuses.Scheduled, item.Status);
        });
        Assert.Equal(firstDate, response.Data.First().AppointmentDate);
        Assert.Equal(secondDate, response.Data.Last().AppointmentDate);
    }
}
