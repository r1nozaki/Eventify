namespace EventApp.Models;

public class Attendance
{
    public Guid RegistrationId { get; set; }
    public DateTime CheckedInAt { get; set; }
    public Guid CheckedInBy { get; set; }
}
