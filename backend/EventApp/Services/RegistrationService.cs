using EventApp.Data;
using Microsoft.EntityFrameworkCore;
using EventApp.DTOs.Common;
using EventApp.DTOs.Queries;
using EventApp.DTOs.Registrations;
using EventApp.Exceptions;
using EventApp.Models;
using EventApp.Models.Enums;
using EventApp.Repositories;

namespace EventApp.Services;

public class RegistrationService(
    IRegistrationRepository registrationRepository,
    IUserRepository userRepository, AppDbContext db, CurrentActor actor) : IRegistrationService
{
    public async Task<RegistrationResponse> RegisterAsync(Guid userId, Guid eventId, CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
                   ?? throw new AppException("User not found.", StatusCodes.Status404NotFound);

        if (user.Role != UserRole.User)
        {
            throw new AppException("Admins cannot register for events.", StatusCodes.Status403Forbidden);
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var eventEntity = await EventLock.AcquireAsync(db, eventId, cancellationToken);

        if (eventEntity.Date < DateTime.UtcNow)
        {
            throw new AppException("Cannot register for a past event.", StatusCodes.Status400BadRequest);
        }

        var existing = await registrationRepository.GetByUserAndEventAsync(userId, eventId, cancellationToken);
        if (existing is not null && existing.Status != RegistrationStatus.Cancelled)
        {
            throw new AppException("You are already registered for this event.", StatusCodes.Status409Conflict);
        }

        var approvedCount = await registrationRepository.CountApprovedByEventIdAsync(eventId, cancellationToken);
        if (approvedCount >= eventEntity.Capacity)
        {
            throw new AppException("Event capacity reached.", StatusCodes.Status409Conflict);
        }

        var registration = existing ?? new ParticipantRegistration
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            EventId = eventId,
            Status = RegistrationStatus.Pending,
            CreatedAt = DateTime.UtcNow,
            User = user,
            Event = eventEntity
        };

        registration.Status = RegistrationStatus.Pending;
        registration.UpdatedAt = DateTime.UtcNow;
        if (existing is null) await registrationRepository.AddAsync(registration, cancellationToken);
        else await registrationRepository.UpdateAsync(registration, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Map(registration);
    }

    public async Task CancelAsync(Guid userId, Guid eventId, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var item = await EventLock.AcquireAsync(db, eventId, cancellationToken);
        var registration = await registrationRepository.GetByUserAndEventAsync(userId, eventId, cancellationToken)
                           ?? throw new AppException("Registration not found.", StatusCodes.Status404NotFound);

        if (registration.Attendance != null || item.Date <= DateTime.UtcNow)
            throw new AppException("Cannot cancel after the event has started.", 409);
        registration.Status = RegistrationStatus.Cancelled;
        registration.UpdatedAt = DateTime.UtcNow;
        await registrationRepository.UpdateAsync(registration, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<RegistrationStreakResponse> GetMyRegistrationStreakAsync(
        Guid userId,
        int? timezoneOffsetMinutes,
        CancellationToken cancellationToken = default)
    {
        var createdDates = await registrationRepository.GetCreatedAtByUserIdAsync(userId, cancellationToken);
        if (createdDates.Count == 0)
        {
            return new RegistrationStreakResponse(0, null);
        }

        var offset = Math.Clamp(timezoneOffsetMinutes ?? 0, -14 * 60, 14 * 60);
        DateTime ToLocalDay(DateTime date) => date.AddMinutes(-offset).Date;

        var activeDays = createdDates
            .Select(ToLocalDay)
            .ToHashSet();

        var today = DateTime.UtcNow.AddMinutes(-offset).Date;
        var yesterday = today.AddDays(-1);
        var cursor = activeDays.Contains(today)
            ? today
            : activeDays.Contains(yesterday)
                ? yesterday
                : DateTime.MinValue;

        var streak = 0;
        while (cursor != DateTime.MinValue && activeDays.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }

        return new RegistrationStreakResponse(streak, createdDates.Max());
    }

    public async Task<PagedResponse<RegistrationResponse>> GetMyRegistrationsAsync(Guid userId, PaginationQuery query, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await registrationRepository.GetByUserIdAsync(userId, query, cancellationToken);
        var mapped = items.Select(Map).ToList();
        var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);

        return new PagedResponse<RegistrationResponse>(mapped, query.PageNumber, query.PageSize, totalCount, totalPages);
    }

    public async Task<PagedResponse<RegistrationResponse>> GetAllAsync(RegistrationQuery query, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await registrationRepository.GetAllAsync(query, cancellationToken);
        var mapped = items.Select(Map).ToList();
        var totalPages = (int)Math.Ceiling(totalCount / (double)query.PageSize);

        return new PagedResponse<RegistrationResponse>(mapped, query.PageNumber, query.PageSize, totalCount, totalPages);
    }

    public async Task<RegistrationResponse> UpdateStatusAsync(Guid registrationId, string status, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var eventId = await db.ParticipantRegistrations.Where(x => x.Id == registrationId)
            .Select(x => (Guid?)x.EventId).SingleOrDefaultAsync(cancellationToken)
            ?? throw new AppException("Registration not found.", 404);
        var item = await EventLock.AcquireAsync(db, eventId, cancellationToken);
        actor.RequireManage(item);
        var registration = await registrationRepository.GetByIdAsync(registrationId, cancellationToken)
                           ?? throw new AppException("Registration not found.", StatusCodes.Status404NotFound);

        if (!Enum.TryParse<RegistrationStatus>(status, true, out var parsedStatus) || !Enum.IsDefined(parsedStatus))
        {
            throw new AppException("Invalid registration status.", StatusCodes.Status400BadRequest);
        }

        if (registration.Status == RegistrationStatus.Cancelled || registration.Attendance != null || item.Date <= DateTime.UtcNow)
            throw new AppException("This registration cannot be moderated.", 409);
        if (parsedStatus == RegistrationStatus.Approved && registration.Status != RegistrationStatus.Approved)
        {
            var approvedCount = await registrationRepository.CountApprovedByEventIdAsync(
                registration.EventId,
                cancellationToken);
            var capacity = registration.Event?.Capacity ?? 0;
            if (approvedCount >= capacity)
            {
                throw new AppException("Event capacity reached.", StatusCodes.Status409Conflict);
            }
        }

        registration.Status = parsedStatus;
        registration.UpdatedAt = DateTime.UtcNow;
        await registrationRepository.UpdateAsync(registration, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(registration);
    }

    private static RegistrationResponse Map(ParticipantRegistration registration)
        => new(
            registration.Id,
            registration.UserId,
            registration.User?.Username ?? string.Empty,
            registration.EventId,
            registration.Event?.Title ?? string.Empty,
            registration.Event?.Category ?? string.Empty,
            registration.Event?.Format ?? string.Empty,
            registration.Status.ToString(),
            registration.CreatedAt, registration.Attendance?.CheckedInAt);
}
