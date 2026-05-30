using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApiFarmaAhorro.Api.Contracts;
using WebApiFarmaAhorro.Api.Data;
using WebApiFarmaAhorro.Api.Models;

namespace WebApiFarmaAhorro.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AppointmentsController : ControllerBase
{
    private readonly AppDbContext _dbContext;

    public AppointmentsController(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<AppointmentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<AppointmentResponse>>> GetAll(
        [FromQuery] AppointmentQueryParameters query,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(query.Status) && !AppointmentStatuses.IsValid(query.Status))
        {
            return BadRequestProblem("Invalid status", "Status must be one of: Scheduled, Completed, Cancelled.");
        }

        var sortBy = query.SortBy?.Trim();
        if (!string.IsNullOrWhiteSpace(sortBy) &&
            !string.Equals(sortBy, "appointmentDate", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(sortBy, "createdAt", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequestProblem("Invalid sortBy", "sortBy must be appointmentDate or createdAt.");
        }

        var sortOrder = query.SortOrder?.Trim();
        if (!string.IsNullOrWhiteSpace(sortOrder) &&
            !string.Equals(sortOrder, "asc", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(sortOrder, "desc", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequestProblem("Invalid sortOrder", "sortOrder must be asc or desc.");
        }

        var appointments = _dbContext.Appointments
            .AsNoTracking()
            .AsQueryable();

        if (query.DoctorId.HasValue)
        {
            appointments = appointments.Where(appointment => appointment.DoctorId == query.DoctorId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status))
        {
            appointments = appointments.Where(appointment => appointment.Status == query.Status);
        }

        if (!string.IsNullOrWhiteSpace(query.PatientName))
        {
            var patientName = query.PatientName.Trim();
            appointments = appointments.Where(appointment => EF.Functions.Like(appointment.PatientName, $"%{patientName}%"));
        }

        if (query.AppointmentDateFrom.HasValue)
        {
            appointments = appointments.Where(appointment => appointment.AppointmentDate >= query.AppointmentDateFrom.Value);
        }

        if (query.AppointmentDateTo.HasValue)
        {
            appointments = appointments.Where(appointment => appointment.AppointmentDate <= query.AppointmentDateTo.Value);
        }

        var descending = string.Equals(sortOrder, "desc", StringComparison.OrdinalIgnoreCase);
        appointments = sortBy?.ToLowerInvariant() switch
        {
            "createdat" => descending
                ? appointments.OrderByDescending(appointment => appointment.CreatedAt)
                : appointments.OrderBy(appointment => appointment.CreatedAt),
            _ => descending
                ? appointments.OrderByDescending(appointment => appointment.AppointmentDate)
                : appointments.OrderBy(appointment => appointment.AppointmentDate)
        };

        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize < 1 ? 10 : Math.Min(query.PageSize, 50);
        var total = await appointments.CountAsync(cancellationToken);

        var data = await appointments
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(appointment => new AppointmentResponse
            {
                Id = appointment.Id,
                DoctorId = appointment.DoctorId,
                DoctorName = appointment.Doctor == null ? null : appointment.Doctor.Name,
                PatientName = appointment.PatientName,
                AppointmentDate = appointment.AppointmentDate,
                DurationMinutes = appointment.DurationMinutes,
                Status = appointment.Status,
                Notes = appointment.Notes,
                CreatedAt = appointment.CreatedAt
            })
            .ToListAsync(cancellationToken);

        return Ok(new PagedResponse<AppointmentResponse>
        {
            Data = data,
            Total = total,
            Page = page,
            PageSize = pageSize
        });
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AppointmentResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var appointment = await _dbContext.Appointments
            .AsNoTracking()
            .Include(item => item.Doctor)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        return appointment is null
            ? AppointmentNotFound(id)
            : Ok(MapAppointment(appointment));
    }

    [HttpPost]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentResponse>> Create(
        CreateAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.PatientName))
        {
            return ValidationError(nameof(request.PatientName), "PatientName is required.");
        }

        var doctor = await _dbContext.Doctors
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == request.DoctorId, cancellationToken);

        if (doctor is null)
        {
            return DoctorNotFound(request.DoctorId);
        }

        if (!doctor.IsActive)
        {
            return ConflictProblem("Inactive doctor", "Appointments cannot be scheduled with an inactive doctor.");
        }

        if (request.Status != AppointmentStatuses.Cancelled &&
            await HasOverlappingAppointmentAsync(request.DoctorId, request.AppointmentDate, request.DurationMinutes, null, cancellationToken))
        {
            return ConflictProblem("Appointment overlap", "The doctor already has an active appointment in the requested time range.");
        }

        var appointment = new Appointment
        {
            DoctorId = request.DoctorId,
            PatientName = request.PatientName.Trim(),
            AppointmentDate = request.AppointmentDate,
            DurationMinutes = request.DurationMinutes,
            Status = request.Status,
            Notes = request.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Appointments.Add(appointment);
        await _dbContext.SaveChangesAsync(cancellationToken);

        appointment.Doctor = doctor;
        var response = MapAppointment(appointment);

        return CreatedAtAction(nameof(GetById), new { id = appointment.Id }, response);
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentResponse>> Update(
        int id,
        UpdateAppointmentRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.PatientName))
        {
            return ValidationError(nameof(request.PatientName), "PatientName is required.");
        }

        var appointment = await _dbContext.Appointments
            .Include(item => item.Doctor)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (appointment is null)
        {
            return AppointmentNotFound(id);
        }

        if (appointment.Status == AppointmentStatuses.Completed)
        {
            return ConflictProblem("Completed appointment", "Completed appointments cannot be modified.");
        }

        var doctor = await _dbContext.Doctors
            .AsNoTracking()
            .FirstOrDefaultAsync(item => item.Id == request.DoctorId, cancellationToken);

        if (doctor is null)
        {
            return DoctorNotFound(request.DoctorId);
        }

        if (request.Status != AppointmentStatuses.Cancelled && !doctor.IsActive)
        {
            return ConflictProblem("Inactive doctor", "Appointments cannot be scheduled with an inactive doctor.");
        }

        if (request.Status != AppointmentStatuses.Cancelled &&
            await HasOverlappingAppointmentAsync(request.DoctorId, request.AppointmentDate, request.DurationMinutes, id, cancellationToken))
        {
            return ConflictProblem("Appointment overlap", "The doctor already has an active appointment in the requested time range.");
        }

        appointment.DoctorId = request.DoctorId;
        appointment.PatientName = request.PatientName.Trim();
        appointment.AppointmentDate = request.AppointmentDate;
        appointment.DurationMinutes = request.DurationMinutes;
        appointment.Status = request.Status;
        appointment.Notes = request.Notes?.Trim();

        await _dbContext.SaveChangesAsync(cancellationToken);

        appointment.Doctor = doctor;
        return Ok(MapAppointment(appointment));
    }

    [HttpPatch("{id:int}/cancel")]
    [ProducesResponseType(typeof(AppointmentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AppointmentResponse>> Cancel(int id, CancellationToken cancellationToken)
    {
        var appointment = await _dbContext.Appointments
            .Include(item => item.Doctor)
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        if (appointment is null)
        {
            return AppointmentNotFound(id);
        }

        if (appointment.Status == AppointmentStatuses.Completed)
        {
            return ConflictProblem("Completed appointment", "Completed appointments cannot be cancelled.");
        }

        appointment.Status = AppointmentStatuses.Cancelled;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return Ok(MapAppointment(appointment));
    }

    private async Task<bool> HasOverlappingAppointmentAsync(
        int doctorId,
        DateTime proposedStart,
        int durationMinutes,
        int? appointmentId,
        CancellationToken cancellationToken)
    {
        var proposedEnd = proposedStart.AddMinutes(durationMinutes);

        var candidatesQuery = _dbContext.Appointments
            .AsNoTracking()
            .Where(appointment =>
                appointment.DoctorId == doctorId &&
                appointment.Status != AppointmentStatuses.Cancelled);

        if (appointmentId.HasValue)
        {
            candidatesQuery = candidatesQuery.Where(appointment => appointment.Id != appointmentId.Value);
        }

        var candidates = await candidatesQuery
            .Select(appointment => new
            {
                appointment.AppointmentDate,
                appointment.DurationMinutes
            })
            .ToListAsync(cancellationToken);

        return candidates.Any(appointment =>
            appointment.AppointmentDate < proposedEnd &&
            proposedStart < appointment.AppointmentDate.AddMinutes(appointment.DurationMinutes));
    }

    private static AppointmentResponse MapAppointment(Appointment appointment) => new()
    {
        Id = appointment.Id,
        DoctorId = appointment.DoctorId,
        DoctorName = appointment.Doctor?.Name,
        PatientName = appointment.PatientName,
        AppointmentDate = appointment.AppointmentDate,
        DurationMinutes = appointment.DurationMinutes,
        Status = appointment.Status,
        Notes = appointment.Notes,
        CreatedAt = appointment.CreatedAt
    };

    private NotFoundObjectResult AppointmentNotFound(int id) => NotFound(new ProblemDetails
    {
        Title = "Appointment not found",
        Detail = $"Appointment with id {id} was not found.",
        Status = StatusCodes.Status404NotFound
    });

    private NotFoundObjectResult DoctorNotFound(int id) => NotFound(new ProblemDetails
    {
        Title = "Doctor not found",
        Detail = $"Doctor with id {id} was not found.",
        Status = StatusCodes.Status404NotFound
    });

    private BadRequestObjectResult BadRequestProblem(string title, string detail) => BadRequest(new ProblemDetails
    {
        Title = title,
        Detail = detail,
        Status = StatusCodes.Status400BadRequest
    });

    private ConflictObjectResult ConflictProblem(string title, string detail) => Conflict(new ProblemDetails
    {
        Title = title,
        Detail = detail,
        Status = StatusCodes.Status409Conflict
    });

    private BadRequestObjectResult ValidationError(string field, string message) => BadRequest(new ValidationProblemDetails(
        new Dictionary<string, string[]> { [field] = new[] { message } })
    {
        Title = "Validation failed",
        Status = StatusCodes.Status400BadRequest
    });
}
