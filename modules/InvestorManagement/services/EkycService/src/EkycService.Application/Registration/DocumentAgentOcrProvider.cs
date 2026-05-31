using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;

namespace EkycService.Registration;

public class DocumentAgentOcrProvider : IDocumentOcrProvider, ITransientDependency
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly DocumentAgentSettings _settings;
    private readonly ILogger<DocumentAgentOcrProvider> _logger;

    public DocumentAgentOcrProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<DocumentAgentSettings> settings,
        ILogger<DocumentAgentOcrProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<RegistrationOcrDataDto> ExtractIdentityDocumentAsync(Stream fileStream, string fileName)
    {
        if (string.IsNullOrWhiteSpace(_settings.BaseUrl))
        {
            throw new InvalidOperationException("DocumentAgent:BaseUrl is not configured.");
        }

        using var client = _httpClientFactory.CreateClient("DocumentAgent");
        client.BaseAddress = new Uri(_settings.BaseUrl);

        var schema = new[]
        {
            new { id = "FullName", label = "Full Name", type = "string" },
            new { id = "IdentityNumber", label = "ID Number", type = "string" },
            new { id = "DateOfBirth", label = "Date of Birth", type = "string" },
            new { id = "Street", label = "Street", type = "string" },
            new { id = "City", label = "City", type = "string" },
            new { id = "Province", label = "Province", type = "string" },
            new { id = "PostalCode", label = "Postal Code", type = "string" },
            new { id = "Country", label = "Country", type = "string" }
        };

        using var requestContent = new MultipartFormDataContent();
        var fileContent = new StreamContent(fileStream);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/octet-stream");
        requestContent.Add(fileContent, "file", fileName);
        requestContent.Add(new StringContent(JsonSerializer.Serialize(schema), Encoding.UTF8, "application/json"), "target_form_schema");
        requestContent.Add(new StringContent("vi"), "language");

        var response = await client.PostAsync("/api/v1/pipeline/extract", requestContent);
        var payload = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("DocumentAgent OCR request failed with status {Status}: {Payload}", response.StatusCode, payload);
            throw new InvalidOperationException("Document OCR failed.");
        }

        var extraction = JsonSerializer.Deserialize<DocumentAgentExtractionResponse>(payload, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });

        if (extraction?.Data.ValueKind != JsonValueKind.Object)
        {
            return new RegistrationOcrDataDto();
        }

        return new RegistrationOcrDataDto
        {
            FullName = GetString(extraction.Data, "FullName"),
            IdentityNumber = GetString(extraction.Data, "IdentityNumber"),
            DateOfBirth = ParseDate(GetString(extraction.Data, "DateOfBirth")),
            Street = GetString(extraction.Data, "Street"),
            City = GetString(extraction.Data, "City"),
            Province = GetString(extraction.Data, "Province"),
            PostalCode = GetString(extraction.Data, "PostalCode"),
            Country = GetString(extraction.Data, "Country")
        };
    }

    private static string GetString(JsonElement element, string key)
    {
        if (element.TryGetProperty(key, out var value))
        {
            if (value.ValueKind == JsonValueKind.String)
            {
                return value.GetString() ?? string.Empty;
            }

            return value.GetRawText();
        }

        return string.Empty;
    }

    private static DateTime? ParseDate(string value)
    {
        return DateTime.TryParse(value, out var parsed) ? parsed : null;
    }

    private sealed class DocumentAgentExtractionResponse
    {
        public JsonElement Data { get; set; }
    }
}
