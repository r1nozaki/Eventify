using System.Data;
using System.Text.Json;
using EventApp.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace EventApp.Services;

public class WarehouseService(AppDbContext db, IConfiguration config)
{
    public async Task LoadAsync(CancellationToken ct)
    {
        var connectionString = config.GetConnectionString("Warehouse")
            ?? throw new InvalidOperationException("ConnectionStrings:Warehouse is required.");
        await using var destination = new NpgsqlConnection(connectionString);
        await destination.OpenAsync(ct);
        // Serialize loaders BEFORE taking the source snapshot, so an older extract cannot overwrite a newer one.
        await using var destinationTx = await destination.BeginTransactionAsync(ct);
        await using (var gate = new NpgsqlCommand("SELECT pg_advisory_xact_lock(84672011)", destination, destinationTx))
            await gate.ExecuteNonQueryAsync(ct);
        await using var sourceTx = await db.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        var observedAt = DateTime.UtcNow;
        var events = await db.Events.IgnoreQueryFilters().AsNoTracking().Select(x => new {
            id = x.Id, title = x.Title, category = x.Category, format = x.Format,
            location = x.Location, organizer_id = x.OrganizerId, venue_id = x.VenueId,
            event_at = x.Date, capacity = x.Capacity, archived_at = x.ArchivedAt
        }).ToListAsync(ct);
        var registrations = await db.ParticipantRegistrations.AsNoTracking().Select(x => new {
            id = x.Id, user_id = x.UserId, event_id = x.EventId, status = (int)x.Status,
            created_at = x.CreatedAt, updated_at = x.UpdatedAt
        }).ToListAsync(ct);
        var history = await db.RegistrationStatusHistory.AsNoTracking().Select(x => new {
            id = x.Id, registration_id = x.RegistrationId, previous_status = (int?)x.PreviousStatus,
            status = (int)x.Status, changed_at = x.ChangedAt, is_baseline = x.IsBaseline
        }).ToListAsync(ct);
        var attendance = await db.Attendances.AsNoTracking().Select(x => new {
            registration_id = x.RegistrationId, checked_in_at = x.CheckedInAt
        }).ToListAsync(ct);
        await sourceTx.CommitAsync(ct);
        var schema = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Warehouse", "schema.sql"), ct);
        await using (var command = new NpgsqlCommand(schema, destination, destinationTx))
            await command.ExecuteNonQueryAsync(ct);
        var payload = JsonSerializer.Serialize(new { events, registrations, history, attendance });
        await using (var command = new NpgsqlCommand("SELECT dw.load(@payload::jsonb, @observed)", destination, destinationTx))
        {
            command.Parameters.AddWithValue("payload", payload);
            command.Parameters.AddWithValue("observed", observedAt);
            await command.ExecuteNonQueryAsync(ct);
        }
        await destinationTx.CommitAsync(ct);
    }
}

public class WarehouseWorker(IServiceScopeFactory scopes, IConfiguration config, ILogger<WarehouseWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!config.GetValue<bool>("Warehouse:Enabled")) return;
        var interval = TimeSpan.FromHours(Math.Max(1, config.GetValue<double?>("Warehouse:IntervalHours") ?? 24));
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopes.CreateScope();
                await scope.ServiceProvider.GetRequiredService<WarehouseService>().LoadAsync(stoppingToken);
                logger.LogInformation("Warehouse load completed");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex) { logger.LogError(ex, "Warehouse load failed; the transaction was rolled back"); }
            await Task.Delay(interval, stoppingToken);
        }
    }
}
