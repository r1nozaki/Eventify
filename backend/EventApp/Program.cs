using EventApp.Data;
using EventApp.Extensions;
using EventApp.Middleware;
using Microsoft.EntityFrameworkCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfiguration) =>
    loggerConfiguration.ReadFrom.Configuration(context.Configuration));

builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddAppServices();
builder.Services.AddAuth(builder.Configuration);
builder.Services.AddApi(builder.Configuration);

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("FrontendPolicy");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");
app.MapHealthChecks("/health/ready");

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
    await SeedData.InitializeAsync(dbContext);
    if (args.Length == 2 && args[0] == "--promote-admin")
    {
        var email = args[1].Trim().ToLowerInvariant();
        var user = await dbContext.Users.SingleAsync(x => x.Email == email);
        user.Role = EventApp.Models.Enums.UserRole.Admin;
        await dbContext.SaveChangesAsync();
        Console.WriteLine("Administrator role assigned. Sign in again to obtain an updated token.");
        return;
    }
    if (args.Contains("--warehouse-load"))
    {
        await scope.ServiceProvider.GetRequiredService<EventApp.Services.WarehouseService>().LoadAsync(CancellationToken.None);
        Console.WriteLine("Warehouse load completed.");
        return;
    }
}

app.Run();
