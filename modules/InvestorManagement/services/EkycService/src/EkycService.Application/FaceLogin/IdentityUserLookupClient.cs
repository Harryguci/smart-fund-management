using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace EkycService.FaceLogin;

public interface IIdentityUserLookupClient
{
    Task<IdentityUserLookupResult?> FindByUserNameAsync(string userName);
}

public sealed class IdentityUserLookupResult
{
    public Guid UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public bool HasInvestorRole { get; init; }
}

public class IdentityUserLookupClient : IIdentityUserLookupClient, ITransientDependency
{
    public const string HttpClientName = "IdentityInternal";

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<IdentityUserLookupClient> _logger;

    public IdentityUserLookupClient(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<IdentityUserLookupClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<IdentityUserLookupResult?> FindByUserNameAsync(string userName)
    {
        var baseUrl = _configuration["RemoteServices:Identity:BaseUrl"]?.TrimEnd('/');
        var apiKey = _configuration["Registration:InternalApiKey"];
        if (string.IsNullOrWhiteSpace(baseUrl) || string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogWarning("Identity lookup is not configured.");
            return null;
        }

        var client = _httpClientFactory.CreateClient(HttpClientName);
        client.DefaultRequestHeaders.Remove("X-Internal-Api-Key");
        client.DefaultRequestHeaders.Add("X-Internal-Api-Key", apiKey);

        var encoded = Uri.EscapeDataString(userName.Trim());
        var response = await client.GetAsync($"{baseUrl}/api/internal/users/by-username/{encoded}");
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Identity lookup failed: {Status}", response.StatusCode);
            return null;
        }

        return await response.Content.ReadFromJsonAsync<IdentityUserLookupResult>();
    }
}
