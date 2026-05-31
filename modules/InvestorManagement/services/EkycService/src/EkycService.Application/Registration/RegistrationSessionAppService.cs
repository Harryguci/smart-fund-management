using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace EkycService.Registration;

[RemoteService(IsEnabled = false)]
public class RegistrationSessionAppService : EkycServiceAppService
{
    private readonly IRepository<RegistrationSession, Guid> _sessionRepository;
    private readonly IRepository<RegistrationVerificationAttempt, Guid> _attemptRepository;
    private readonly IDocumentOcrProvider _documentOcrProvider;
    private readonly IFaceTemplateProvider _faceTemplateProvider;
    private readonly IFaceVerificationProvider _faceVerificationProvider;
    private readonly ILogger<RegistrationSessionAppService> _logger;

    public RegistrationSessionAppService(
        IRepository<RegistrationSession, Guid> sessionRepository,
        IRepository<RegistrationVerificationAttempt, Guid> attemptRepository,
        IDocumentOcrProvider documentOcrProvider,
        IFaceTemplateProvider faceTemplateProvider,
        IFaceVerificationProvider faceVerificationProvider,
        ILogger<RegistrationSessionAppService> logger)
    {
        _sessionRepository = sessionRepository;
        _attemptRepository = attemptRepository;
        _documentOcrProvider = documentOcrProvider;
        _faceTemplateProvider = faceTemplateProvider;
        _faceVerificationProvider = faceVerificationProvider;
        _logger = logger;
    }

    public virtual async Task<RegistrationSessionDto> CreateSessionAsync()
    {
        var session = new RegistrationSession(GuidGenerator.Create());
        await _sessionRepository.InsertAsync(session, autoSave: true);
        return MapSession(session);
    }

    public virtual async Task<RegistrationSessionDto> UploadDocumentAsync(Guid sessionId, Stream documentStream, string fileName, string contentType)
    {
        var session = await GetSessionAsync(sessionId);

        await using var copyStream = new MemoryStream();
        await documentStream.CopyToAsync(copyStream);
        var imageBytes = copyStream.ToArray();

        var template = await _faceTemplateProvider.ExtractTemplateAsync(imageBytes);
        await using var ocrStream = new MemoryStream(imageBytes, writable: false);
        var ocr = await _documentOcrProvider.ExtractIdentityDocumentAsync(ocrStream, fileName);

        session.SetDocument(fileName, contentType, imageBytes, template);
        session.UpdateOcrData(
            ocr.FullName,
            ocr.IdentityNumber,
            ocr.DateOfBirth,
            ocr.Street,
            ocr.City,
            ocr.Province,
            ocr.PostalCode,
            ocr.Country);

        await _sessionRepository.UpdateAsync(session, autoSave: true);
        return MapSession(session);
    }

    public virtual async Task<RegistrationSessionDto> GetSessionStatusAsync(Guid sessionId)
    {
        var session = await GetSessionAsync(sessionId);
        return MapSession(session);
    }

    public virtual async Task<RegistrationSessionDto> UpdateSessionAsync(Guid sessionId, UpdateRegistrationSessionDto input)
    {
        var session = await GetSessionAsync(sessionId);
        session.UpdateOcrData(
            input.FullName,
            input.IdentityNumber,
            input.DateOfBirth,
            input.Street,
            input.City,
            input.Province,
            input.PostalCode,
            input.Country);
        await _sessionRepository.UpdateAsync(session, autoSave: true);
        return MapSession(session);
    }

    public virtual async Task<TrackerStartResultDto> StartTrackerAsync(Guid sessionId)
    {
        var session = await GetSessionAsync(sessionId);
        var trackerId = GuidGenerator.Create();
        session.StartTracker(trackerId);
        await _sessionRepository.UpdateAsync(session, autoSave: true);
        return new TrackerStartResultDto
        {
            TrackerId = trackerId,
            Session = MapSession(session)
        };
    }

    public virtual async Task<TrackerFeedResultDto> FeedTrackerAsync(Guid sessionId, Guid trackerId, TrackerFeedRequestDto input)
    {
        var session = await GetSessionAsync(sessionId);
        if (session.ActiveTrackerId != trackerId)
        {
            throw new BusinessException("EkycService:TrackerNotFound");
        }

        var imageBytes = Convert.FromBase64String(NormalizeBase64(input.ImageBase64));
        var similarity = await _faceVerificationProvider.VerifyAsync(
            session.DocumentFaceTemplate ?? throw new BusinessException("EkycService:DocumentFaceMissing"),
            imageBytes);

        var matched = similarity >= _faceVerificationProvider.GetMatchingThreshold();
        if (matched)
        {
            session.RecordSuccessfulDirection(input.Direction, similarity);
        }
        else
        {
            session.MarkVerificationFailure(similarity);
        }

        var attempt = new RegistrationVerificationAttempt(GuidGenerator.Create())
        {
            SessionId = session.Id,
            Direction = input.Direction.Trim().ToLowerInvariant(),
            SimilarityScore = similarity,
            Succeeded = matched,
            ImageBytes = imageBytes
        };
        await _attemptRepository.InsertAsync(attempt, autoSave: true);

        await _sessionRepository.UpdateAsync(session, autoSave: true);

        return new TrackerFeedResultDto
        {
            Matched = matched,
            SimilarityScore = similarity,
            Direction = input.Direction,
            Session = MapSession(session),
            Message = matched ? "Capture accepted." : "Face did not match the document."
        };
    }

    public virtual async Task<TrackerFeedResultDto> VerifyFaceAsync(Guid sessionId, TrackerFeedRequestDto input)
    {
        var tracker = await StartTrackerAsync(sessionId);
        return await FeedTrackerAsync(sessionId, tracker.TrackerId, input);
    }

    public virtual async Task StopTrackerAsync(Guid sessionId, Guid trackerId)
    {
        var session = await GetSessionAsync(sessionId);
        session.StopTracker(trackerId);
        await _sessionRepository.UpdateAsync(session, autoSave: true);
    }

    public virtual async Task<CompleteRegistrationSessionResultDto> CompleteSessionAsync(Guid sessionId)
    {
        var session = await GetSessionAsync(sessionId);
        try
        {
            var token = session.Complete();
            await _sessionRepository.UpdateAsync(session, autoSave: true);
            return new CompleteRegistrationSessionResultDto
            {
                CompletionToken = token,
                Session = MapSession(session)
            };
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Attempted to complete unverified eKYC session {SessionId}", sessionId);
            throw new BusinessException("EkycService:SessionNotVerified");
        }
    }

    public virtual async Task<CompletedSessionValidationDto> ValidateCompletedSessionAsync(Guid sessionId, string completionToken)
    {
        var session = await GetSessionAsync(sessionId);
        if (session.Status != RegistrationSessionStatus.Completed ||
            !string.Equals(session.CompletionToken, completionToken, StringComparison.Ordinal))
        {
            throw new BusinessException("EkycService:SessionValidationFailed");
        }

        return new CompletedSessionValidationDto
        {
            SessionId = session.Id,
            FullName = session.FullName,
            IdentityNumber = session.IdentityNumber,
            DateOfBirth = session.DateOfBirth,
            Street = session.Street,
            City = session.City,
            Province = session.Province,
            PostalCode = session.PostalCode,
            Country = session.Country,
            SimilarityScore = session.BestSimilarityScore
        };
    }

    private async Task<RegistrationSession> GetSessionAsync(Guid sessionId)
    {
        var session = await _sessionRepository.GetAsync(sessionId);
        return session ?? throw new BusinessException("EkycService:SessionNotFound");
    }

    private static string NormalizeBase64(string base64)
    {
        var commaIndex = base64.IndexOf(',');
        return commaIndex >= 0 ? base64[(commaIndex + 1)..] : base64;
    }

    private static RegistrationSessionDto MapSession(RegistrationSession session)
    {
        return new RegistrationSessionDto
        {
            Id = session.Id,
            Status = (RegistrationSessionStatusDto)session.Status,
            OcrData = new RegistrationOcrDataDto
            {
                FullName = session.FullName,
                IdentityNumber = session.IdentityNumber,
                DateOfBirth = session.DateOfBirth,
                Street = session.Street,
                City = session.City,
                Province = session.Province,
                PostalCode = session.PostalCode,
                Country = session.Country
            },
            DocumentFaceDetected = session.DocumentFaceDetected,
            FaceVerified = session.FaceVerified,
            BestSimilarityScore = session.BestSimilarityScore,
            ActiveTrackerId = session.ActiveTrackerId,
            RequiredDirections = session.GetRequiredDirections(),
            CompletedDirections = session.GetCompletedDirections(),
            SuccessfulCaptureCount = session.GetCompletedDirections().Count,
            CanComplete = session.HasCompletedRequiredDirections() && session.DocumentFaceDetected,
            CompletionToken = session.CompletionToken
        };
    }
}
