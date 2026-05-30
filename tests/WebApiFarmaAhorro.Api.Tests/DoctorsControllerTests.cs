using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WebApiFarmaAhorro.Api.Contracts;
using WebApiFarmaAhorro.Api.Controllers;
using WebApiFarmaAhorro.Api.Models;

namespace WebApiFarmaAhorro.Api.Tests;

public sealed class DoctorsControllerTests : ControllerTestBase
{
    [Fact]
    public async Task Create_ReturnsBadRequest_WhenNameIsEmpty()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await using var dbContext = await CreateDbContextAsync(connection);
        var controller = new DoctorsController(dbContext);

        var result = await controller.Create(new CreateDoctorRequest
        {
            Name = "",
            Specialty = "Cardiology",
            IsActive = true
        }, CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        var validation = Assert.IsType<ValidationProblemDetails>(badRequest.Value);
        Assert.Equal(400, validation.Status);
        Assert.Contains(nameof(CreateDoctorRequest.Name), validation.Errors.Keys);
    }

    [Fact]
    public async Task Delete_ReturnsConflict_WhenDoctorHasFutureActiveAppointments()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await using var dbContext = await CreateDbContextAsync(connection);
        var doctor = await CreateDoctorAsync(dbContext);
        await CreateAppointmentAsync(dbContext, doctor.Id, DateTime.UtcNow.AddDays(1));
        var controller = new DoctorsController(dbContext);

        var result = await controller.Delete(doctor.Id, CancellationToken.None);

        var conflict = Assert.IsType<ConflictObjectResult>(result);
        var problem = Assert.IsType<ProblemDetails>(conflict.Value);
        Assert.Equal("Doctor has future active appointments", problem.Title);
        Assert.Equal(409, problem.Status);
    }

    [Fact]
    public async Task Delete_DeactivatesDoctor_WhenDoctorHasNoFutureActiveAppointments()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await using var dbContext = await CreateDbContextAsync(connection);
        var doctor = await CreateDoctorAsync(dbContext);
        await CreateAppointmentAsync(
            dbContext,
            doctor.Id,
            DateTime.UtcNow.AddDays(1),
            status: AppointmentStatuses.Cancelled);
        var controller = new DoctorsController(dbContext);

        var result = await controller.Delete(doctor.Id, CancellationToken.None);

        Assert.IsType<NoContentResult>(result);

        var doctorFromDatabase = await dbContext.Doctors.SingleAsync(item => item.Id == doctor.Id);
        Assert.False(doctorFromDatabase.IsActive);
    }
}
