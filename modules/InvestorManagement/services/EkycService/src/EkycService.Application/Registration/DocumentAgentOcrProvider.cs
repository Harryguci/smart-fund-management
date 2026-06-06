using System;
using System.Net.Http;
using System.Net.Sockets;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp.DependencyInjection;

namespace EkycService.Registration;

public class GeminiDocumentOcrProvider : IDocumentOcrProvider, ITransientDependency
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly GeminiOcrSettings _settings;
    private readonly ILogger<GeminiDocumentOcrProvider> _logger;

    public GeminiDocumentOcrProvider(
        IHttpClientFactory httpClientFactory,
        IOptions<GeminiOcrSettings> settings,
        ILogger<GeminiDocumentOcrProvider> logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<RegistrationOcrDataDto> ExtractIdentityDocumentAsync(Stream fileStream, string fileName)
    {
        if (string.IsNullOrWhiteSpace(_settings.ApiKey))
        {
            throw new InvalidOperationException("GeminiOcr:ApiKey is not configured.");
        }

        using var client = _httpClientFactory.CreateClient("Gemini");
        client.BaseAddress = new Uri(_settings.BaseUrl);
        client.DefaultRequestHeaders.Add("x-goog-api-key", _settings.ApiKey);

        var imageBytes = await ReadAllBytesAsync(fileStream);
        var mimeType = GetMimeType(fileName);
        var schema = new
        {
            type = "object",
            properties = new Dictionary<string, object>
            {
                ["FullName"] = new { type = "string" },
                ["IdentityNumber"] = new { type = "string" },
                ["DateOfBirth"] = new { type = "string" },
                ["Street"] = new { type = "string" },
                ["City"] = new { type = "string" },
                ["Province"] = new { type = "string" },
                ["PostalCode"] = new { type = "string" },
                ["Country"] = new { type = "string" }
            },
            required = new[]
            {
                "FullName",
                "IdentityNumber",
                "DateOfBirth",
                "Street",
                "City",
                "Province",
                "PostalCode",
                "Country"
            }
        };

        var requestBody = new
        {
            contents = new[]
            {
                new
                {
                    role = "user",
                    parts = new object[]
                    {
                        new { text = "Extract identity document fields from this image. Return only valid JSON matching the schema." },
                        new
                        {
                            inline_data = new
                            {
                                mime_type = mimeType,
                                data = Convert.ToBase64String(imageBytes)
                            }
                        }
                    }
                }
            },
            generationConfig = new
            {
                responseMimeType = "application/json",
                responseJsonSchema = schema
            }
        };

        try
        {
            var response = await client.PostAsync(
                $"/v1beta/models/{_settings.Model}:generateContent",
                new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json"));
            var payload = await response.Content.ReadAsStringAsync();
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Gemini OCR request failed with status {Status}: {Payload}", response.StatusCode, payload);
                throw new InvalidOperationException("Document OCR failed.");
            }

            var extractionJson = ExtractTextFromGeminiResponse(payload);
            using var extractionDoc = JsonDocument.Parse(extractionJson);
            var data = extractionDoc.RootElement;
            if (data.ValueKind != JsonValueKind.Object)
            {
                _logger.LogWarning("Gemini OCR returned non-object JSON: {Payload}", extractionJson);
                return new RegistrationOcrDataDto();
            }

            var result = new RegistrationOcrDataDto
            {
                FullName = GetString(data, "FullName"),
                IdentityNumber = GetString(data, "IdentityNumber"),
                DateOfBirth = ParseDate(GetString(data, "DateOfBirth")),
                Street = GetString(data, "Street"),
                City = GetString(data, "City"),
                Province = GetString(data, "Province"),
                PostalCode = GetString(data, "PostalCode"),
                Country = GetString(data, "Country")
            };

            if (string.IsNullOrWhiteSpace(result.FullName) &&
                string.IsNullOrWhiteSpace(result.IdentityNumber))
            {
                _logger.LogWarning("Gemini OCR returned empty identity fields: {Payload}", extractionJson);
            }

            return result;
        }
        catch (HttpRequestException ex) when (ex.InnerException is SocketException socketEx && socketEx.SocketErrorCode == SocketError.ConnectionRefused)
        {
            var message = $"Gemini OCR is not reachable at {_settings.BaseUrl}. Check GeminiOcr:ApiKey and network access before uploading an ID document.";
            _logger.LogWarning(ex, message);
            throw new InvalidOperationException(message, ex);
        }
    }

    private static async Task<byte[]> ReadAllBytesAsync(Stream stream)
    {
        if (stream is MemoryStream memoryStream)
        {
            return memoryStream.ToArray();
        }

        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);
        return buffer.ToArray();
    }

    private static string GetMimeType(string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            ".webp" => "image/webp",
            ".heic" => "image/heic",
            ".heif" => "image/heif",
            _ => "application/octet-stream"
        };
    }

    private static string ExtractTextFromGeminiResponse(string payload)
    {
        using var doc = JsonDocument.Parse(payload);
        var candidates = doc.RootElement.GetProperty("candidates");
        if (candidates.GetArrayLength() == 0)
        {
            throw new InvalidOperationException("Gemini OCR returned no candidates.");
        }

        var parts = candidates[0]
            .GetProperty("content")
            .GetProperty("parts");

        var builder = new StringBuilder();
        foreach (var part in parts.EnumerateArray())
        {
            if (part.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
            {
                builder.Append(text.GetString());
            }
        }

        var textOutput = builder.ToString().Trim();
        if (string.IsNullOrWhiteSpace(textOutput))
        {
            throw new InvalidOperationException("Gemini OCR returned an empty response.");
        }

        return textOutput;
    }

    private static string GetString(JsonElement element, string key)
    {
        if (TryGetPropertyIgnoreCase(element, key, out var value))
        {
            if (value.ValueKind == JsonValueKind.String)
            {
                return value.GetString() ?? string.Empty;
            }

            return value.GetRawText();
        }

        return string.Empty;
    }

    private static bool TryGetPropertyIgnoreCase(JsonElement element, string key, out JsonElement value)
    {
        if (element.TryGetProperty(key, out value))
        {
            return true;
        }

        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, key, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private static DateTime? ParseDate(string value)
    {
        return DateTime.TryParse(value, out var parsed) ? parsed : null;
    }

}
