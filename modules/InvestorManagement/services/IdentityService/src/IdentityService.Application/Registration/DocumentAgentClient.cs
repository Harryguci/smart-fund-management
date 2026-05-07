using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace IdentityService.Registration;

public class DocumentAgentClient : IDocumentAgentClient, ITransientDependency
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DocumentAgentClient> _logger;

    public DocumentAgentClient(
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration,
        ILogger<DocumentAgentClient> logger)
    {
        _httpClientFactory = httpClientFactory;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<OcrIdentityResultDto> ExtractIdentityDocumentAsync(Stream fileStream, string fileName)
    {
        var baseUrl = _configuration["DocumentAgent:BaseUrl"];
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            _logger.LogWarning("DocumentAgent:BaseUrl is not configured.");
            return new OcrIdentityResultDto();
        }

        using var client = _httpClientFactory.CreateClient("DocumentAgent");
        client.BaseAddress = new Uri(baseUrl);

        var schema = new[]
        {
            new { id = "FullName", label = "Full Name", type = "string" },
            new { id = "IdentityNumber", label = "ID/CCCD Number", type = "string" },
            new { id = "DateOfBirth", label = "Date of Birth (YYYY-MM-DD)", type = "string" },
            new { id = "Street", label = "Street Address", type = "string" },
            new { id = "City", label = "City/District", type = "string" },
            new { id = "Province", label = "Province/State", type = "string" },
            new { id = "Country", label = "Country", type = "string" }
        };

        var schemaJson = JsonSerializer.Serialize(schema);

        using var requestContent = new MultipartFormDataContent();
        
        var fileContent = new StreamContent(fileStream);
        // Add content type if we can guess it, but application/octet-stream is fine
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/octet-stream");
        
        requestContent.Add(fileContent, "file", fileName);
        requestContent.Add(new StringContent(schemaJson, Encoding.UTF8, "application/json"), "target_form_schema");
        requestContent.Add(new StringContent("vi"), "language"); // Assuming Vietnamese

        try
        {
            var response = await client.PostAsync("/api/v1/pipeline/extract", requestContent);
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<DocumentAgentExtractionResponse>(responseJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (result?.Data != null)
            {
                return new OcrIdentityResultDto
                {
                    FullName = GetStringValue(result.Data, "FullName"),
                    IdentityNumber = GetStringValue(result.Data, "IdentityNumber"),
                    DateOfBirth = GetStringValue(result.Data, "DateOfBirth"),
                    Street = GetStringValue(result.Data, "Street"),
                    City = GetStringValue(result.Data, "City"),
                    Province = GetStringValue(result.Data, "Province"),
                    Country = GetStringValue(result.Data, "Country")
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to extract identity document using DocumentAgent.");
        }

        return new OcrIdentityResultDto();
    }

    private string? GetStringValue(JsonElement data, string key)
    {
        if (data.TryGetProperty(key, out var prop))
        {
            if (prop.ValueKind == JsonValueKind.String)
                return prop.GetString();
            if (prop.ValueKind == JsonValueKind.Number)
                return prop.GetRawText();
        }
        return null;
    }

    private class DocumentAgentExtractionResponse
    {
        public string? Status { get; set; }
        public string? Job_id { get; set; }
        public JsonElement Data { get; set; }
    }
}
