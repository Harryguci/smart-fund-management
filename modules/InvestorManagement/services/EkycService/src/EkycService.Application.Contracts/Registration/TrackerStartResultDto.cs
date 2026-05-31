using System;

namespace EkycService.Registration;

public class TrackerStartResultDto
{
    public Guid TrackerId { get; set; }
    public RegistrationSessionDto Session { get; set; } = new();
}
