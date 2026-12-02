using System.Security.Claims;
using EventApp.Exceptions;
using EventApp.Models;

namespace EventApp.Services;

public class CurrentActor(IHttpContextAccessor accessor)
{
    public bool CanManage(Event item) => IsAdmin ||
        (accessor.HttpContext?.User.IsInRole("Organizer") == true &&
         Guid.TryParse(accessor.HttpContext.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && item.OrganizerId == id);
    public Guid Id => Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
        ? id : throw new UnauthorizedAccessException();
    public bool IsAdmin => accessor.HttpContext?.User.IsInRole("Admin") == true;
    public void RequireManage(Event item)
    {
        if (!CanManage(item))
            throw new AppException("Only the event organizer can manage this event.", 403);
    }
}
