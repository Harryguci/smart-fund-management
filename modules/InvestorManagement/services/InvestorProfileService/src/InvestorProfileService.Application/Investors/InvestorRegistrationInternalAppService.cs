using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.BlobStoring;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.EventBus.Distributed;
using Volo.Abp.Uow;
using Volo.Abp.Validation;

namespace InvestorProfileService.Investors;

/// <summary>
/// Server-to-server registration helpers (API key). Not exposed as dynamic API.
/// </summary>
public class InvestorRegistrationInternalAppService : InvestorProfileServiceAppService, ITransientDependency
{
    private readonly IInvestorRepository _investorRepository;
    private readonly IRepository<InvestorIdentityDocument, Guid> _documentRepository;
    private readonly IBlobContainer<InvestorIdentityDocumentContainer> _documentBlobContainer;
    private readonly IDataFilter _dataFilter;
    private readonly InvestorRegistrationStorageOptions _storageOptions;
    private readonly IDistributedEventBus _distributedEventBus;

    public InvestorRegistrationInternalAppService(
        IInvestorRepository investorRepository,
        IRepository<InvestorIdentityDocument, Guid> documentRepository,
        IBlobContainer<InvestorIdentityDocumentContainer> documentBlobContainer,
        IDataFilter dataFilter,
        IOptions<InvestorRegistrationStorageOptions> storageOptions,
        IDistributedEventBus distributedEventBus)
    {
        _investorRepository = investorRepository;
        _documentRepository = documentRepository;
        _documentBlobContainer = documentBlobContainer;
        _dataFilter = dataFilter;
        _storageOptions = storageOptions.Value;
        _distributedEventBus = distributedEventBus;
    }

    public virtual async Task<InvestorDto> CreateProfileForRegistrationAsync(CreateInvestorDto input)
    {
        var normalizedEmail = input.Email.Trim().ToLowerInvariant();
        var normalizedIdentity = input.IdentityNumber.Trim();

        var existingInvestor = await _investorRepository.FindByUserIdAsync(input.UserId);
        if (existingInvestor != null)
        {
            throw new BusinessException("InvestorProfileService:UserAlreadyHasProfile")
                .WithData("UserId", input.UserId);
        }

        if (!await _investorRepository.IsEmailUniqueAsync(normalizedEmail))
        {
            throw new BusinessException("InvestorProfileService:EmailAlreadyExists")
                .WithData("Email", normalizedEmail);
        }

        if (!await _investorRepository.IsIdentityNumberUniqueAsync(normalizedIdentity))
        {
            throw new BusinessException("InvestorProfileService:IdentityNumberAlreadyExists")
                .WithData("IdentityNumber", normalizedIdentity);
        }

        var address = new Address(
            input.Address.Street,
            input.Address.City,
            input.Address.Province,
            input.Address.PostalCode,
            input.Address.Country);

        var investor = new Investor(
            GuidGenerator.Create(),
            input.UserId,
            input.FullName,
            input.DateOfBirth,
            normalizedIdentity,
            normalizedEmail,
            input.Phone,
            address);

        var retriedAfterSoftDeleteCleanup = false;
        while (true)
        {
            try
            {
                await _investorRepository.InsertAsync(investor);
                await CurrentUnitOfWork!.SaveChangesAsync();
                break;
            }
            catch (Exception ex) when (TryMapUniqueConstraint(ex, normalizedEmail, normalizedIdentity, input.UserId, out var mapped))
            {
                if (!retriedAfterSoftDeleteCleanup &&
                    mapped.Code == "InvestorProfileService:IdentityNumberAlreadyExists" &&
                    await TryRemoveSoftDeletedInvestorByIdentityAsync(normalizedIdentity))
                {
                    retriedAfterSoftDeleteCleanup = true;
                    continue;
                }

                throw mapped;
            }
        }

        await _distributedEventBus.PublishAsync(new InvestorRegisteredIntegrationEvent
        {
            InvestorId = investor.Id,
            UserId = investor.UserId,
            FullName = investor.FullName,
            Email = investor.Email,
            PhoneNumber = investor.Phone,
            OccurredAtUtc = DateTime.UtcNow,
            CorrelationId = investor.Id.ToString("N"),
            ActionContext = "pending_review"
        });

        return ObjectMapper.Map<Investor, InvestorDto>(investor);
    }

    [DisableValidation]
    public virtual async Task<InvestorIdentityDocumentDto> SaveIdentityDocumentAsync(
        Guid investorId,
        Stream fileStream,
        string originalFileName,
        string contentType)
    {
        await _investorRepository.GetAsync(investorId);

        if (fileStream.CanSeek && fileStream.Length > _storageOptions.MaxFileBytes)
        {
            throw new BusinessException("InvestorProfileService:IdentityDocumentTooLarge");
        }

        var normalizedContentType = (contentType ?? string.Empty).ToLowerInvariant();
        if (!_storageOptions.AllowedContentTypes.Contains(normalizedContentType))
        {
            throw new BusinessException("InvestorProfileService:IdentityDocumentTypeNotAllowed");
        }

        var safeName = Path.GetFileName(originalFileName);
        if (string.IsNullOrWhiteSpace(safeName))
        {
            safeName = "document";
        }

        var blobName = $"{investorId:N}/{GuidGenerator.Create():N}_{safeName}";
        await using var copy = new MemoryStream();
        await fileStream.CopyToAsync(copy);
        if (copy.Length > _storageOptions.MaxFileBytes)
        {
            throw new BusinessException("InvestorProfileService:IdentityDocumentTooLarge");
        }
        copy.Position = 0;

        await _documentBlobContainer.SaveAsync(blobName, copy, overrideExisting: false);

        var size = copy.Length;

        var entity = new InvestorIdentityDocument(
            GuidGenerator.Create(),
            investorId,
            safeName,
            contentType ?? "application/octet-stream",
            blobName,
            size);

        try
        {
            await _documentRepository.InsertAsync(entity);
        }
        catch
        {
            await _documentBlobContainer.DeleteAsync(blobName);
            throw;
        }

        return new InvestorIdentityDocumentDto
        {
            Id = entity.Id,
            InvestorId = entity.InvestorId,
            OriginalFileName = entity.OriginalFileName,
            ContentType = entity.ContentType,
            SizeBytes = entity.SizeBytes
        };
    }

    public virtual async Task DeleteProfileForRollbackAsync(Guid investorId)
    {
        var docs = await _documentRepository.GetListAsync(x => x.InvestorId == investorId);
        foreach (var d in docs)
        {
            try
            {
                await _documentBlobContainer.DeleteAsync(d.StorageRelativePath);
            }
            catch
            {
                // best-effort cleanup
            }
            await _documentRepository.DeleteAsync(d);
        }

        try
        {
            await _investorRepository.HardDeleteAsync(x => x.Id == investorId);
        }
        catch (EntityNotFoundException)
        {
            // already removed
        }
    }

    public virtual async Task<InvestorDto> GetProfileByUserIdForInternalAsync(Guid userId)
    {
        var investor = await _investorRepository.FindByUserIdAsync(userId);
        if (investor is null)
        {
            throw new BusinessException("InvestorProfileService:InvestorNotFound")
                .WithData("UserId", userId);
        }

        return ObjectMapper.Map<Investor, InvestorDto>(investor);
    }

    private static bool TryMapUniqueConstraint(
        Exception ex,
        string email,
        string identityNumber,
        Guid userId,
        out BusinessException mapped)
    {
        mapped = null!;
        var pg = ex.InnerException;
        var sqlState = pg?.GetType().GetProperty("SqlState")?.GetValue(pg) as string;
        if (!string.Equals(sqlState, "23505", StringComparison.Ordinal))
        {
            return false;
        }

        var constraint = pg?.GetType().GetProperty("ConstraintName")?.GetValue(pg) as string ?? string.Empty;
        if (constraint.Contains("IdentityNumber", StringComparison.OrdinalIgnoreCase))
        {
            mapped = new BusinessException("InvestorProfileService:IdentityNumberAlreadyExists")
                .WithData("IdentityNumber", identityNumber);
            return true;
        }

        if (constraint.Contains("Email", StringComparison.OrdinalIgnoreCase))
        {
            mapped = new BusinessException("InvestorProfileService:EmailAlreadyExists")
                .WithData("Email", email);
            return true;
        }

        if (constraint.Contains("UserId", StringComparison.OrdinalIgnoreCase))
        {
            mapped = new BusinessException("InvestorProfileService:UserAlreadyHasProfile")
                .WithData("UserId", userId);
            return true;
        }

        return false;
    }

    private async Task<bool> TryRemoveSoftDeletedInvestorByIdentityAsync(string identityNumber)
    {
        using (_dataFilter.Disable<ISoftDelete>())
        {
            var stale = await _investorRepository.FindAsync(x => x.IdentityNumber == identityNumber && x.IsDeleted);
            if (stale == null)
            {
                return false;
            }

            await _investorRepository.HardDeleteAsync(x => x.Id == stale.Id);
            return true;
        }
    }
}
