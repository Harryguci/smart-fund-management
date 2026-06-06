using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using IdentityService.Registration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Validation;

namespace IdentityService.Registration;

[RemoteService(IsEnabled = false)]
public class InvestorPortalRegistrationAppService : ApplicationService, ITransientDependency
{
    public const string InvestorProfileHttpClientName = "InvestorProfileInternal";

    private readonly IdentityUserManager _userManager;
    private readonly IdentityRoleManager _roleManager;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<InvestorPortalRegistrationAppService> _logger;

    public InvestorPortalRegistrationAppService(
        IdentityUserManager userManager,
        IdentityRoleManager roleManager,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<InvestorPortalRegistrationAppService> logger)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    [DisableValidation]
    public virtual Task RegisterInvestorAsync(RegisterInvestorPublicDto dto, Stream? documentStream, string? documentFileName, string? documentContentType)
    {
        return RegisterInvestorInternalAsync(
            dto.UserName,
            dto.EmailAddress,
            dto.Password,
            dto.Phone,
            new CompletedEkycSessionResponse
            {
                FullName = dto.FullName,
                IdentityNumber = dto.IdentityNumber,
                DateOfBirth = dto.DateOfBirth,
                Street = dto.Street,
                City = dto.City,
                Province = dto.Province,
                PostalCode = dto.PostalCode,
                Country = dto.Country
            },
            documentStream,
            documentFileName,
            documentContentType);
    }

    [DisableValidation]
    public virtual async Task RegisterInvestorAsync(FinalizeInvestorPublicRegistrationDto dto)
    {
        var ekycBaseUrl = _configuration["RemoteServices:Ekyc:BaseUrl"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(ekycBaseUrl))
        {
            throw new BusinessException("IdentityService:RegistrationNotConfigured");
        }

        var ekycData = await ValidateEkycSessionAsync(ekycBaseUrl, dto.EkycSessionId, dto.EkycCompletionToken);
        await RegisterInvestorInternalAsync(
            dto.UserName,
            dto.EmailAddress,
            dto.Password,
            dto.Phone,
            ekycData,
            null,
            null,
            null,
            dto.EkycSessionId);
    }

    private async Task RegisterInvestorInternalAsync(
        string userName,
        string emailAddress,
        string password,
        string phone,
        CompletedEkycSessionResponse ekycData,
        Stream? documentStream,
        string? documentFileName,
        string? documentContentType,
        Guid? ekycSessionId = null)
    {
        var baseUrl = _configuration["RemoteServices:InvestorProfile:BaseUrl"]?.TrimEnd('/');
        var apiKey = _configuration["Registration:InternalApiKey"];
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(apiKey))
        {
            throw new BusinessException("IdentityService:RegistrationNotConfigured");
        }

        IdentityUser? user = null;
        try
        {
            user = new IdentityUser(GuidGenerator.Create(), userName, emailAddress, CurrentTenant.Id);
            user.SetEmailConfirmed(true);

            var createResult = await _userManager.CreateAsync(user, password);
            if (!createResult.Succeeded)
            {
                var msg = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new BusinessException("IdentityService:InvestorRegistrationFailed")
                    .WithData("Details", msg);
            }

            var investorRole = await _roleManager.FindByNameAsync("Investor");
            if (investorRole == null)
            {
                throw new BusinessException("IdentityService:InvestorRoleMissing");
            }

            await _userManager.AddToRoleAsync(user, investorRole.Name!);

            var client = _httpClientFactory.CreateClient(InvestorProfileHttpClientName);
            client.DefaultRequestHeaders.Remove("X-Internal-Api-Key");
            client.DefaultRequestHeaders.Add("X-Internal-Api-Key", apiKey);

            var profilePayload = new
            {
                userId = user.Id,
                fullName = ekycData.FullName,
                dateOfBirth = ekycData.DateOfBirth,
                identityNumber = ekycData.IdentityNumber,
                email = emailAddress,
                phone,
                address = new
                {
                    street = ekycData.Street ?? string.Empty,
                    city = ekycData.City ?? string.Empty,
                    province = ekycData.Province ?? string.Empty,
                    postalCode = ekycData.PostalCode ?? string.Empty,
                    country = ekycData.Country ?? string.Empty
                }
            };

            var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            var profileResponse = await client.PostAsJsonAsync($"{baseUrl}/api/internal/investors/profiles", profilePayload, jsonOptions);
            if (!profileResponse.IsSuccessStatusCode)
            {
                var body = await profileResponse.Content.ReadAsStringAsync();
                _logger.LogWarning("Investor profile creation failed: {Status} {Body}", profileResponse.StatusCode, body);
                var downstreamCode = TryExtractRemoteErrorCode(body);
                if (!string.IsNullOrWhiteSpace(downstreamCode))
                {
                    throw new BusinessException(downstreamCode);
                }

                throw new BusinessException("IdentityService:InvestorProfileCreationFailed");
            }

            var investor = await profileResponse.Content.ReadFromJsonAsync<InvestorProfileIdResponse>(jsonOptions);
            if (investor == null || investor.Id == Guid.Empty)
            {
                throw new BusinessException("IdentityService:InvestorProfileCreationFailed");
            }

            if (documentStream != null && documentStream.Length > 0 && !string.IsNullOrWhiteSpace(documentFileName))
            {
                try
                {
                    using var content = new MultipartFormDataContent();
                    var streamContent = new StreamContent(documentStream);
                    streamContent.Headers.ContentType = MediaTypeHeaderValue.Parse(documentContentType ?? "application/octet-stream");
                    content.Add(streamContent, "file", documentFileName);
                    var docResponse = await client.PostAsync($"{baseUrl}/api/internal/investors/profiles/{investor.Id}/identity-document", content);
                    if (!docResponse.IsSuccessStatusCode)
                    {
                        var docBody = await docResponse.Content.ReadAsStringAsync();
                        _logger.LogWarning("Identity document upload failed: {Status} {Body}", docResponse.StatusCode, docBody);
                        await TryDeleteProfileAsync(client, baseUrl, investor.Id);
                        throw new BusinessException("IdentityService:IdentityDocumentUploadFailed");
                    }
                }
                catch (BusinessException)
                {
                    throw;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Identity document upload error");
                    await TryDeleteProfileAsync(client, baseUrl, investor.Id);
                    throw new BusinessException("IdentityService:IdentityDocumentUploadFailed");
                }
            }

            if (ekycSessionId.HasValue && ekycSessionId.Value != Guid.Empty)
            {
                await TryEnrollFaceCredentialAsync(user.Id, ekycSessionId.Value);
            }
        }
        catch (BusinessException)
        {
            if (user != null)
            {
                await TryDeleteUserAsync(user);
            }

            throw;
        }
        catch (Exception)
        {
            if (user != null)
            {
                await TryDeleteUserAsync(user);
            }

            throw;
        }
    }

    private async Task TryEnrollFaceCredentialAsync(Guid userId, Guid registrationSessionId)
    {
        var ekycBaseUrl = _configuration["RemoteServices:Ekyc:BaseUrl"]?.TrimEnd('/');
        var apiKey = _configuration["Registration:InternalApiKey"];
        if (string.IsNullOrWhiteSpace(ekycBaseUrl) || string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogWarning("Face credential enroll skipped: Ekyc or internal API key not configured.");
            return;
        }

        try
        {
            var client = _httpClientFactory.CreateClient(IdentityServiceApplicationModule.EkycHttpClientName);
            client.DefaultRequestHeaders.Remove("X-Internal-Api-Key");
            client.DefaultRequestHeaders.Add("X-Internal-Api-Key", apiKey);

            var response = await client.PostAsJsonAsync(
                $"{ekycBaseUrl}/api/internal/ekyc/face-credentials/enroll",
                new { userId, registrationSessionId });

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                _logger.LogWarning(
                    "Face credential enroll failed for user {UserId}: {Status} {Body}",
                    userId,
                    response.StatusCode,
                    body);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Face credential enroll error for user {UserId}", userId);
        }
    }

    private async Task TryDeleteProfileAsync(HttpClient client, string baseUrl, Guid investorId)
    {
        try
        {
            await client.DeleteAsync($"{baseUrl}/api/internal/investors/profiles/{investorId}");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Rollback: failed to delete investor profile {Id}", investorId);
        }
    }

    private async Task TryDeleteUserAsync(IdentityUser user)
    {
        try
        {
            await _userManager.DeleteAsync(user);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Rollback: failed to delete user {UserId}", user.Id);
        }
    }

    private sealed class InvestorProfileIdResponse
    {
        public Guid Id { get; set; }
    }

    private sealed class CompletedEkycSessionResponse
    {
        public Guid SessionId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string IdentityNumber { get; set; } = string.Empty;
        public DateTime? DateOfBirth { get; set; }
        public string? Street { get; set; }
        public string? City { get; set; }
        public string? Province { get; set; }
        public string? PostalCode { get; set; }
        public string? Country { get; set; }
    }

    private static string? TryExtractRemoteErrorCode(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.TryGetProperty("error", out var errorNode) &&
                errorNode.ValueKind == JsonValueKind.Object &&
                errorNode.TryGetProperty("code", out var codeNode) &&
                codeNode.ValueKind == JsonValueKind.String)
            {
                return codeNode.GetString();
            }
        }
        catch
        {
            // Ignore parse failures and keep fallback behavior.
        }

        return null;
    }

    private async Task<CompletedEkycSessionResponse> ValidateEkycSessionAsync(string baseUrl, Guid sessionId, string completionToken)
    {
        var client = _httpClientFactory.CreateClient(IdentityServiceApplicationModule.EkycHttpClientName);
        var response = await client.PostAsJsonAsync(
            $"{baseUrl}/api/ekyc/registration/session/{sessionId}/validate-completion",
            new { completionToken });

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("eKYC validation failed: {Status} {Body}", response.StatusCode, body);
            throw new BusinessException("IdentityService:EkycValidationFailed");
        }

        var payload = await response.Content.ReadFromJsonAsync<CompletedEkycSessionResponse>();
        if (payload == null)
        {
            throw new BusinessException("IdentityService:EkycValidationFailed");
        }

        return payload;
    }
}
