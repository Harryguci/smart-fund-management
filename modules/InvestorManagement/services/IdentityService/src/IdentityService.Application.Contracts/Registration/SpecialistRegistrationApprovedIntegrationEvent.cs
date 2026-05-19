using System;
using Volo.Abp.EventBus;

namespace IdentityService.Registration;

[EventName("specialist.registration.approved")]
public sealed class SpecialistRegistrationApprovedIntegrationEvent
{
    public Guid RequestId { get; set; }
    public Guid UserId { get; set; }
    public string? Email { get; set; }
    public DateTime OccurredAtUtc { get; set; }
}
