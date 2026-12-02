using EventApp.Data;
using EventApp.Exceptions;
using EventApp.Models;
using EventApp.Models.Enums;
using EventApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventApp.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class OperationsController(AppDbContext db, CurrentActor actor) : ControllerBase
{
    [HttpGet("users")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Users([FromQuery] string? search, CancellationToken ct)
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Email.Contains(search) || x.Username.Contains(search));
        return Ok(await query.OrderBy(x => x.Username).Take(100)
            .Select(x => new { x.Id, x.Username, x.Email, Role = x.Role.ToString() }).ToListAsync(ct));
    }

    [HttpGet("categories")]
    [AllowAnonymous]
    public async Task<IActionResult> Categories(CancellationToken ct)
        => Ok(await db.EventCategories.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct));

    [HttpGet("venues")]
    [AllowAnonymous]
    public async Task<IActionResult> Venues(CancellationToken ct)
        => Ok(await db.Venues.AsNoTracking().OrderBy(x => x.Name).ToListAsync(ct));

    public record VenueRequest(string Name, string Address, string City);

    [HttpPost("venues")]
    [Authorize(Roles = "Admin,Organizer")]
    public async Task<IActionResult> CreateVenue(VenueRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 300 ||
            string.IsNullOrWhiteSpace(request.Address) || request.Address.Length > 500 ||
            string.IsNullOrWhiteSpace(request.City) || request.City.Length > 100)
            throw new AppException("Name, address and city are required and must fit their limits.", 400);
        var venue = new Venue { Id = Guid.NewGuid(), Name = request.Name.Trim(), Address = request.Address.Trim(), City = request.City.Trim() };
        db.Venues.Add(venue);
        await db.SaveChangesAsync(ct);
        return Created($"/api/venues/{venue.Id}", venue);
    }

    [HttpGet("registrations/{id:guid}/history")]
    [Authorize(Roles = "User,Admin,Organizer")]
    public async Task<IActionResult> History(Guid id, CancellationToken ct)
    {
        var registration = await db.ParticipantRegistrations.IgnoreQueryFilters().Include(x => x.Event)
            .SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new AppException("Registration not found.", 404);
        if (registration.UserId != actor.Id) actor.RequireManage(registration.Event!);
        return Ok(await db.RegistrationStatusHistory.Where(x => x.RegistrationId == id)
            .OrderBy(x => x.ChangedAt).ThenBy(x => x.Id)
            .Select(x => new { x.Id, x.PreviousStatus, x.Status, x.ChangedAt, x.IsBaseline }).ToListAsync(ct));
    }

    [HttpPost("registrations/{id:guid}/attendance")]
    [Authorize(Roles = "Admin,Organizer")]
    public async Task<IActionResult> CheckIn(Guid id, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var eventId = await db.ParticipantRegistrations.Where(x => x.Id == id).Select(x => (Guid?)x.EventId)
            .SingleOrDefaultAsync(ct) ?? throw new AppException("Registration not found.", 404);
        var item = await EventLock.AcquireAsync(db, eventId, ct);
        actor.RequireManage(item);
        var registration = await db.ParticipantRegistrations.Include(x => x.Attendance).SingleAsync(x => x.Id == id, ct);
        if (registration.Status != RegistrationStatus.Approved)
            throw new AppException("Only approved participants can check in.", 409);
        if (item.Date > DateTime.UtcNow)
            throw new AppException("Check-in opens when the event starts.", 409);
        if (registration.Attendance == null)
        {
            registration.Attendance = new Attendance { RegistrationId = id, CheckedInAt = DateTime.UtcNow, CheckedInBy = actor.Id };
            await db.SaveChangesAsync(ct);
        }
        await tx.CommitAsync(ct);
        return Ok(new { registration.Attendance.RegistrationId, registration.Attendance.CheckedInAt });
    }

    [HttpPut("users/{id:guid}/organizer")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> MakeOrganizer(Guid id, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new AppException("User not found.", 404);
        if (user.Role == UserRole.Admin) throw new AppException("An administrator cannot be demoted here.", 409);
        user.Role = UserRole.Organizer;
        await db.SaveChangesAsync(ct);
        return Ok(new { user.Id, Role = user.Role.ToString() });
    }
}
