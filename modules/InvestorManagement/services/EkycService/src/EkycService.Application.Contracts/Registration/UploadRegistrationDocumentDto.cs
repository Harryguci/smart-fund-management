using System.ComponentModel.DataAnnotations;

namespace EkycService.Registration;

public class UploadRegistrationDocumentDto
{
    [Required]
    public string FileName { get; set; } = string.Empty;

    [Required]
    public string ContentType { get; set; } = string.Empty;

    [Required]
    public string DataBase64 { get; set; } = string.Empty;
}
