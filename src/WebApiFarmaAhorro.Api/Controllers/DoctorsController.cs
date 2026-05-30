using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApiFarmaAhorro.Api.Contracts;
using WebApiFarmaAhorro.Api.Data;
using WebApiFarmaAhorro.Api.Models;

namespace WebApiFarmaAhorro.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class DoctorsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public DoctorsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<DoctorResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<DoctorResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var doctors = await _dbContext.Doctors
            .AsNoTracking()
            .OrderBy(doctor => doctor.Name)
            .Select(doctor => new DoctorResponse
            {
                Id = doctor.Id,
                Name = doctor.Name,
                Specialty = doctor.Specialty,
                IsActive = doctor.IsActive,
                CreatedAt = doctor.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(doctors);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(DoctorResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DoctorResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var doctor = await _dbContext.Doctors
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        return doctor is null
            ? DoctorNotFound(id)
            : Ok(MapDoctor(doctor));
    }

    [HttpPost]
    [ProducesResponseType(typeof(DoctorResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DoctorResponse>> Create(CreateDoctorRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return ValidationError(nameof(request.Name), "Name is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Specialty))
        {
            return ValidationError(nameof(request.Specialty), "Specialty is required.");
        }

        var doctor = new Doctor
        {
            Name = request.Name.Trim(),
            Specialty = request.Specialty.Trim(),
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Doctors.Add(doctor);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var response = MapDoctor(doctor);
        return CreatedAtAction(nameof(GetById), new { id = doctor.Id }, response);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(DoctorResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DoctorResponse>> Update(int id, UpdateDoctorRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return ValidationError(nameof(request.Name), "Name is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Specialty))
        {
            return ValidationError(nameof(request.Specialty), "Specialty is required.");
        }

        var doctor = await _dbContext.Doctors.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (doctor is null)
        {
            return DoctorNotFound(id);
        }

        doctor.Name = request.Name.Trim();
        doctor.Specialty = request.Specialty.Trim();
        doctor.IsActive = request.IsActive;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(MapDoctor(doctor));
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var doctor = await _dbContext.Doctors.FirstOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (doctor is null)
        {
            return DoctorNotFound(id);
        }

        var hasFutureActiveAppointments = await _dbContext.Appointments
            .AsNoTracking()
            .AnyAsync(appointment =>
                appointment.DoctorId == id &&
                appointment.Status != AppointmentStatuses.Cancelled &&
                appointment.AppointmentDate > DateTime.UtcNow,
                cancellationToken);

        if (hasFutureActiveAppointments)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Doctor has future active appointments",
                Detail = "A doctor with future active appointments cannot be deleted.",
                Status = StatusCodes.Status409Conflict
            });
        }

        // Keep historical appointments intact by deactivating the doctor instead of removing the row.
        doctor.IsActive = false;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return NoContent();
    }

    private static DoctorResponse MapDoctor(Doctor doctor) => new()
    {
        Id = doctor.Id,
        Name = doctor.Name,
        Specialty = doctor.Specialty,
        IsActive = doctor.IsActive,
        CreatedAt = doctor.CreatedAt
    };

    private NotFoundObjectResult DoctorNotFound(int id) => NotFound(new ProblemDetails
    {
        Title = "Doctor not found",
        Detail = $"Doctor with id {id} was not found.",
        Status = StatusCodes.Status404NotFound
    });

    private BadRequestObjectResult ValidationError(string field, string message) => BadRequest(new ValidationProblemDetails(
        new Dictionary<string, string[]> { [field] = new[] { message } })
    {
        Title = "Validation failed",
        Status = StatusCodes.Status400BadRequest
    });
}
