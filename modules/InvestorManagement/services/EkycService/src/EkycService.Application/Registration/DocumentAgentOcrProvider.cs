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
            var extraction = JsonSerializer.Deserialize<GeminiExtractionResponse>(extractionJson, new JsonSerializerOptions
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

    private sealed class GeminiExtractionResponse
    {
        public JsonElement Data { get; set; }
    }
}
