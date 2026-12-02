using EventApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace EventApp.Controllers;

[ApiController]
[Route("api/analytics")]
[Authorize(Roles = "Admin,Organizer")]
public class AnalyticsController(IConfiguration config, CurrentActor actor, WarehouseService warehouse) : ControllerBase
{
    [HttpPost("refresh")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Refresh(CancellationToken ct)
    {
        await warehouse.LoadAsync(ct);
        return Ok(new { message = "Warehouse refreshed." });
    }

    [HttpGet("events")]
    public async Task<IActionResult> Events(CancellationToken ct)
    {
        if (config.GetConnectionString("Warehouse") is not { } connectionString)
            return StatusCode(503, new { message = "Warehouse is not configured." });
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = new NpgsqlCommand("""
            SELECT event_id, title, category, format, event_at, registrations, approved,
                   attendance, capacity, occupancy_percent, attendance_percent, observed_at
            FROM mart.event_metrics WHERE (@admin OR organizer_id = @actor)
            ORDER BY event_at DESC LIMIT 500
            """, connection);
        command.Parameters.AddWithValue("admin", actor.IsAdmin);
        command.Parameters.AddWithValue("actor", actor.Id);
        try
        {
            await using var reader = await command.ExecuteReaderAsync(ct);
            var rows = new List<Dictionary<string, object?>>();
            while (await reader.ReadAsync(ct))
            {
                var row = new Dictionary<string, object?>();
                for (var i = 0; i < reader.FieldCount; i++) row[reader.GetName(i)] = reader.IsDBNull(i) ? null : reader.GetValue(i);
                rows.Add(row);
            }
            return Ok(rows);
        }
        catch (PostgresException ex) when (ex.SqlState is "42P01" or "3F000")
        { return StatusCode(503, new { message = "Run the first warehouse load." }); }
    }
}
