using System;
using System.Collections.Generic;

namespace EkycService.Registration;

public class RegistrationSessionDto
{
    public Guid Id { get; set; }
    public RegistrationSessionStatusDto Status { get; set; }
    public RegistrationOcrDataDto OcrData { get; set; } = new();
    public bool DocumentFaceDetected { get; set; }
    public bool FaceVerified { get; set; }
    public float? BestSimilarityScore { get; set; }
    public Guid? ActiveTrackerId { get; set; }
    public List<string> RequiredDirections { get; set; } = [];
    public List<string> CompletedDirections { get; set; } = [];
    public int SuccessfulCaptureCount { get; set; }
    public bool CanComplete { get; set; }
    public string? CompletionToken { get; set; }
}
