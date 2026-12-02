using EventApp.Models.Enums;

namespace EventApp.Models;

public class RegistrationStatusHistory
{
    public long Id { get; set; }
    public Guid RegistrationId { get; set; }
    public RegistrationStatus? PreviousStatus { get; set; }
    public RegistrationStatus Status { get; set; }
    public DateTime ChangedAt { get; set; }
    // Baselines describe a state observed at migration, not a reconstructed transition.
    public bool IsBaseline { get; set; }
}
