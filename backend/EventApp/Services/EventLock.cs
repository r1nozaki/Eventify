using EventApp.Data;
using EventApp.Exceptions;
using EventApp.Models;
using Microsoft.EntityFrameworkCore;

namespace EventApp.Services;

public static class EventLock
{
    // Every capacity/status/attendance mutation locks the same parent row first.
    // Call inside a transaction and load registrations only after acquiring the lock.
    public static async Task<Event> AcquireAsync(AppDbContext db, Guid id, CancellationToken ct)
        => await db.Events.FromSqlInterpolated($"SELECT * FROM \"Events\" WHERE \"Id\" = {id} FOR UPDATE")
            .SingleOrDefaultAsync(ct) ?? throw new AppException("Event not found or archived.", 404);
}
