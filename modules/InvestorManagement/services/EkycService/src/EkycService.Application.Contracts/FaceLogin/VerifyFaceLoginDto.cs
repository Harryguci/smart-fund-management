using System.ComponentModel.DataAnnotations;

namespace EkycService.FaceLogin;

public class VerifyFaceLoginDto
{
    [Required]
    [StringLength(256)]
    public string UserName { get; set; } = string.Empty;

    [Required]
    public string ImageBase64 { get; set; } = string.Empty;
}
