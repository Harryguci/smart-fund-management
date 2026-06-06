using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using IdentityService.FaceLogin;
using Microsoft.Extensions.Options;
using Shouldly;
using Xunit;

namespace IdentityService.FaceLogin;

public class FaceLoginAssertionValidatorTests
{
    private const string SigningKey = "sfms-face-login-assertion-key-change-in-production-2026";

    [Fact]
    public void Should_validate_assertion_created_with_matching_key()
    {
        var settings = Options.Create(new FaceLoginSettings { AssertionSigningKey = SigningKey });
        var issuer = new FaceLoginAssertionService(settings);
        var validator = new FaceLoginAssertionValidator(settings);

        var userId = Guid.NewGuid();
        var token = issuer.CreateAssertion(userId, out _, out _);
        var result = validator.Validate(token);

        result.IsValid.ShouldBeTrue();
        result.UserId.ShouldBe(userId);
        result.Jti.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public void Should_reject_assertion_with_wrong_purpose()
    {
        var settings = Options.Create(new FaceLoginSettings { AssertionSigningKey = SigningKey });
        var validator = new FaceLoginAssertionValidator(settings);
        var handler = new JwtSecurityTokenHandler();
        var key = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(SigningKey));
        var credentials = new Microsoft.IdentityModel.Tokens.SigningCredentials(key, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256);
        var token = handler.WriteToken(new JwtSecurityToken(
            issuer: "EkycService",
            audience: "IdentityService",
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, Guid.NewGuid().ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new Claim("purpose", "other")
            },
            expires: DateTime.UtcNow.AddMinutes(1),
            signingCredentials: credentials));

        validator.Validate(token).IsValid.ShouldBeFalse();
    }
}

internal sealed class FaceLoginAssertionService
{
    private readonly FaceLoginSettings _settings;

    public FaceLoginAssertionService(IOptions<FaceLoginSettings> settings)
    {
        _settings = settings.Value;
    }

    public string CreateAssertion(Guid userId, out string jti, out DateTime expiresAtUtc)
    {
        jti = Guid.NewGuid().ToString("N");
        expiresAtUtc = DateTime.UtcNow.AddSeconds(60);
        var handler = new JwtSecurityTokenHandler();
        var key = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(_settings.AssertionSigningKey));
        var credentials = new Microsoft.IdentityModel.Tokens.SigningCredentials(key, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256);
        return handler.WriteToken(new JwtSecurityToken(
            issuer: "EkycService",
            audience: "IdentityService",
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
                new Claim(JwtRegisteredClaimNames.Jti, jti),
                new Claim("purpose", FaceLoginAssertionValidator.PurposeClaim)
            },
            expires: expiresAtUtc,
            signingCredentials: credentials));
    }
}
