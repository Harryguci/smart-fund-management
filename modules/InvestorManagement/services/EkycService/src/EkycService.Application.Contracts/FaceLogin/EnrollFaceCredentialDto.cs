using System;
using System.ComponentModel.DataAnnotations;

namespace EkycService.FaceLogin;

public class EnrollFaceCredentialDto
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    public Guid RegistrationSessionId { get; set; }
}
