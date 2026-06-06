using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EkycService.FaceLogin;

public interface IFaceLoginAssertionService
{
    string CreateAssertion(Guid userId, out string jti, out DateTime expiresAtUtc);

    FaceLoginAssertionValidationResult ValidateAssertion(string assertion);
}

public sealed class FaceLoginAssertionValidationResult
{
    public bool IsValid { get; init; }
    public Guid UserId { get; init; }
    public string Jti { get; init; } = string.Empty;
    public string? FailureReason { get; init; }

    public static FaceLoginAssertionValidationResult Success(Guid userId, string jti) =>
        new() { IsValid = true, UserId = userId, Jti = jti };

    public static FaceLoginAssertionValidationResult Failed(string reason) =>
        new() { IsValid = false, FailureReason = reason };
}

public class FaceLoginAssertionService : IFaceLoginAssertionService
{
    public const string PurposeClaim = "face_login";

    private readonly FaceLoginSettings _settings;

    public FaceLoginAssertionService(IOptions<FaceLoginSettings> settings)
    {
        _settings = settings.Value;
    }

    public string CreateAssertion(Guid userId, out string jti, out DateTime expiresAtUtc)
    {
        EnsureSigningKeyConfigured();

        jti = Guid.NewGuid().ToString("N");
        expiresAtUtc = DateTime.UtcNow.AddSeconds(_settings.AssertionLifetimeSeconds);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new(JwtRegisteredClaimNames.Jti, jti),
            new("purpose", PurposeClaim)
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.AssertionSigningKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: "EkycService",
            audience: "IdentityService",
            claims: claims,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public FaceLoginAssertionValidationResult ValidateAssertion(string assertion)
    {
        if (string.IsNullOrWhiteSpace(assertion))
        {
            return FaceLoginAssertionValidationResult.Failed("missing_assertion");
        }

        try
        {
            EnsureSigningKeyConfigured();
            var handler = new JwtSecurityTokenHandler();
            var parameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = "EkycService",
                ValidateAudience = true,
                ValidAudience = "IdentityService",
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.AssertionSigningKey)),
                ClockSkew = TimeSpan.FromSeconds(5)
            };

            var principal = handler.ValidateToken(assertion, parameters, out _);
            var purpose = principal.FindFirst("purpose")?.Value;
            if (!string.Equals(purpose, PurposeClaim, StringComparison.Ordinal))
            {
                return FaceLoginAssertionValidationResult.Failed("invalid_purpose");
            }

            var sub = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                      ?? principal.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            var jti = principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value;
            if (!Guid.TryParse(sub, out var userId) || string.IsNullOrWhiteSpace(jti))
            {
                return FaceLoginAssertionValidationResult.Failed("invalid_claims");
            }

            return FaceLoginAssertionValidationResult.Success(userId, jti);
        }
        catch (Exception)
        {
            return FaceLoginAssertionValidationResult.Failed("invalid_assertion");
        }
    }

    private void EnsureSigningKeyConfigured()
    {
        if (string.IsNullOrWhiteSpace(_settings.AssertionSigningKey) || _settings.AssertionSigningKey.Length < 32)
        {
            throw new InvalidOperationException("FaceLogin:AssertionSigningKey must be at least 32 characters.");
        }
    }
}
