using NotificationService.Api.Contracts;
using NotificationService.Api.Infrastructure;
using Xunit;

namespace NotificationService.Api.Tests;

public sealed class NotificationDtoMapperTests
{
    [Fact]
    public void ToDto_ForInvestorRegistered_MapsDeepLinkMetadata()
    {
        var investorId = Guid.NewGuid();
        var model = new NotificationReadModel
        {
            Id = Guid.NewGuid(),
            SourceEvent = "investor.registered",
            SourceCorrelationId = investorId.ToString("D"),
            Title = "title",
            Body = "body",
            Category = "InvestorRegistration",
            Severity = "info",
            CreatedAt = DateTimeOffset.UtcNow
        };

        var dto = NotificationDtoMapper.ToDto(model);

        Assert.Equal("investor", dto.TargetType);
        Assert.Equal(investorId.ToString("D"), dto.TargetId);
        Assert.Equal("pending_review", dto.ActionContext);
        Assert.Contains($"/admin/investors/{investorId:D}", dto.DeepLink);
    }

    [Fact]
    public void ToDto_ForCertificateRequest_UsesVariablesJson()
    {
        var requestId = Guid.NewGuid();
        var model = new NotificationReadModel
        {
            Id = Guid.NewGuid(),
            SourceEvent = "fund.certificate.request.status.changed",
            SourceCorrelationId = $"{requestId:N}:approved",
            Title = "title",
            Body = "body",
            Category = "FundCertificate",
            Severity = "info",
            VariablesJson = $"{{\"targetType\":\"certificate_request\",\"targetId\":\"{requestId:D}\",\"actionContext\":\"approved\"}}",
            CreatedAt = DateTimeOffset.UtcNow
        };

        var dto = NotificationDtoMapper.ToDto(model);

        Assert.Equal("certificate_request", dto.TargetType);
        Assert.Equal(requestId.ToString("D"), dto.TargetId);
        Assert.Contains($"/admin/funds/certificates?requestId=", dto.DeepLink);
    }

    [Fact]
    public void ToDto_ForOtherEvents_DoesNotMapDeepLinkMetadata()
    {
        var model = new NotificationReadModel
        {
            Id = Guid.NewGuid(),
            SourceEvent = "payments.deposit.confirmed",
            SourceCorrelationId = Guid.NewGuid().ToString("N"),
            Title = "title",
            Body = "body",
            Category = "Payment",
            Severity = "info",
            CreatedAt = DateTimeOffset.UtcNow
        };

        var dto = NotificationDtoMapper.ToDto(model);

        Assert.Null(dto.TargetType);
        Assert.Null(dto.TargetId);
        Assert.Null(dto.ActionContext);
        Assert.Null(dto.DeepLink);
    }
}
