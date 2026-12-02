using EventApp.Models;
using Microsoft.EntityFrameworkCore;

namespace EventApp.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<ParticipantRegistration> ParticipantRegistrations => Set<ParticipantRegistration>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<EventCategory> EventCategories => Set<EventCategory>();
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Attendance> Attendances => Set<Attendance>();
    public DbSet<RegistrationStatusHistory> RegistrationStatusHistory => Set<RegistrationStatusHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        modelBuilder.Entity<EventCategory>(b => {
            b.HasKey(x => x.Code);
            b.Property(x => x.Code).HasMaxLength(50);
            b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        });
        modelBuilder.Entity<Venue>(b => {
            b.HasKey(x => x.Id);
            b.Property(x => x.Name).HasMaxLength(300).IsRequired();
            b.Property(x => x.Address).HasMaxLength(500).IsRequired();
            b.Property(x => x.City).HasMaxLength(100).IsRequired();
        });
        modelBuilder.Entity<Event>(b => {
            b.HasQueryFilter(x => x.ArchivedAt == null);
            b.Property(x => x.MeetingUrl).HasMaxLength(2000);
            b.HasOne<User>().WithMany().HasForeignKey(x => x.OrganizerId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<Venue>().WithMany().HasForeignKey(x => x.VenueId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<EventCategory>().WithMany().HasForeignKey(x => x.Category).OnDelete(DeleteBehavior.Restrict);
            b.ToTable(t => {
                t.HasCheckConstraint("CK_Events_Capacity", "\"Capacity\" > 0");
                t.HasCheckConstraint("CK_Events_Format", "\"Format\" IN ('online','offline','hybrid')");
            });
        });
        modelBuilder.Entity<ParticipantRegistration>(b => {
            b.HasOne(x => x.Event).WithMany(x => x.Registrations).HasForeignKey(x => x.EventId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne(x => x.User).WithMany(x => x.Registrations).HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            b.ToTable(t => t.HasCheckConstraint("CK_Registrations_Status", "\"Status\" BETWEEN 0 AND 3"));
        });
        modelBuilder.Entity<RegistrationStatusHistory>(b => {
            b.HasKey(x => x.Id);
            b.HasOne<ParticipantRegistration>().WithMany().HasForeignKey(x => x.RegistrationId).OnDelete(DeleteBehavior.Restrict);
            b.HasIndex(x => new { x.RegistrationId, x.ChangedAt, x.Id });
        });
        modelBuilder.Entity<Attendance>(b => {
            b.HasKey(x => x.RegistrationId);
            b.HasOne<ParticipantRegistration>().WithOne(x => x.Attendance).HasForeignKey<Attendance>(x => x.RegistrationId).OnDelete(DeleteBehavior.Restrict);
            b.HasOne<User>().WithMany().HasForeignKey(x => x.CheckedInBy).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
