using System;
using System.Collections.Generic;
using System.Linq;
using Volo.Abp.Domain.Entities.Auditing;

namespace EkycService.Registration;

public class RegistrationSession : FullAuditedAggregateRoot<Guid>
{
    public RegistrationSessionStatus Status { get; private set; }
    public string FullName { get; private set; } = string.Empty;
    public string IdentityNumber { get; private set; } = string.Empty;
    public DateTime? DateOfBirth { get; private set; }
    public string Street { get; private set; } = string.Empty;
    public string City { get; private set; } = string.Empty;
    public string Province { get; private set; } = string.Empty;
    public string PostalCode { get; private set; } = string.Empty;
    public string Country { get; private set; } = string.Empty;
    public string DocumentFileName { get; private set; } = string.Empty;
    public string DocumentContentType { get; private set; } = string.Empty;
    public byte[]? DocumentImage { get; private set; }
    public byte[]? DocumentFaceTemplate { get; private set; }
    public bool DocumentFaceDetected { get; private set; }
    public Guid? ActiveTrackerId { get; private set; }
    public bool FaceVerified { get; private set; }
    public float? BestSimilarityScore { get; private set; }
    public string RequiredDirections { get; private set; } = "front,left,right";
    public string CompletedDirections { get; private set; } = string.Empty;
    public string? CompletionToken { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    protected RegistrationSession()
    {
    }

    public RegistrationSession(Guid id)
        : base(id)
    {
        Status = RegistrationSessionStatus.Draft;
    }

    public void SetDocument(string fileName, string contentType, byte[] imageBytes, byte[] faceTemplate)
    {
        DocumentFileName = fileName;
        DocumentContentType = contentType;
        DocumentImage = imageBytes;
        DocumentFaceTemplate = faceTemplate;
        DocumentFaceDetected = true;
        Status = RegistrationSessionStatus.DocumentReviewed;
    }

    public void UpdateOcrData(
        string fullName,
        string identityNumber,
        DateTime? dateOfBirth,
        string street,
        string city,
        string province,
        string postalCode,
        string country)
    {
        FullName = fullName.Trim();
        IdentityNumber = identityNumber.Trim();
        DateOfBirth = dateOfBirth;
        Street = street.Trim();
        City = city.Trim();
        Province = province.Trim();
        PostalCode = postalCode.Trim();
        Country = country.Trim();

        if (DocumentFaceDetected)
        {
            Status = RegistrationSessionStatus.DocumentReviewed;
        }
    }

    public void StartTracker(Guid trackerId)
    {
        ActiveTrackerId = trackerId;
        if (Status == RegistrationSessionStatus.DocumentReviewed || Status == RegistrationSessionStatus.Draft)
        {
            Status = RegistrationSessionStatus.FaceVerificationInProgress;
        }
    }

    public void StopTracker(Guid trackerId)
    {
        if (ActiveTrackerId == trackerId)
        {
            ActiveTrackerId = null;
        }
    }

    public void RecordSuccessfulDirection(string direction, float similarityScore)
    {
        var normalizedDirection = direction.Trim().ToLowerInvariant();
        var directions = GetCompletedDirections();
        if (!directions.Contains(normalizedDirection))
        {
            directions.Add(normalizedDirection);
            CompletedDirections = string.Join(",", directions);
        }

        BestSimilarityScore = !BestSimilarityScore.HasValue
            ? similarityScore
            : Math.Max(BestSimilarityScore.Value, similarityScore);

        FaceVerified = HasCompletedRequiredDirections();
        Status = FaceVerified ? RegistrationSessionStatus.Verified : RegistrationSessionStatus.FaceVerificationInProgress;
    }

    public void MarkVerificationFailure(float similarityScore)
    {
        BestSimilarityScore = !BestSimilarityScore.HasValue
            ? similarityScore
            : Math.Max(BestSimilarityScore.Value, similarityScore);

        if (Status == RegistrationSessionStatus.DocumentReviewed)
        {
            Status = RegistrationSessionStatus.FaceVerificationInProgress;
        }
    }

    public string Complete()
    {
        if (!DocumentFaceDetected || !FaceVerified)
        {
            throw new InvalidOperationException("The eKYC session is not verified yet.");
        }

        if (Status == RegistrationSessionStatus.Completed && !string.IsNullOrWhiteSpace(CompletionToken))
        {
            return CompletionToken;
        }

        Status = RegistrationSessionStatus.Completed;
        CompletedAt = DateTime.UtcNow;
        CompletionToken = Guid.NewGuid().ToString("N");
        return CompletionToken;
    }

    public bool HasCompletedRequiredDirections()
    {
        var completed = GetCompletedDirections();
        return GetRequiredDirections().All(completed.Contains);
    }

    public List<string> GetRequiredDirections()
    {
        return RequiredDirections
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.ToLowerInvariant())
            .ToList();
    }

    public List<string> GetCompletedDirections()
    {
        return CompletedDirections
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => x.ToLowerInvariant())
            .Distinct()
            .ToList();
    }
}
