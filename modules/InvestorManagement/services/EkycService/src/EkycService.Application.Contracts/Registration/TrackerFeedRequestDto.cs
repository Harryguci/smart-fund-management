using System.ComponentModel.DataAnnotations;

namespace EkycService.Registration;

public class TrackerFeedRequestDto
{
    [Required]
    public string ImageBase64 { get; set; } = string.Empty;

    [Required]
    [StringLength(32)]
    public string Direction { get; set; } = string.Empty;
}
