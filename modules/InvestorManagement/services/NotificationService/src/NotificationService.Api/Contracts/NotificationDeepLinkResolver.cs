using System.Text.Json;
using SmartFund.Notification.Contracts;

namespace NotificationService.Api.Contracts;

public static class NotificationDeepLinkResolver
{
    public static (string? TargetType, string? TargetId, string? ActionContext, string? DeepLink) Resolve(
        string sourceEvent,
        string sourceCorrelationId,
        string? variablesJson)
    {
        var variables = ParseVariables(variablesJson);
        if (variables is not null)
        {
            variables.TryGetValue(NotificationDeepLinkVariables.TargetType, out var targetType);
            variables.TryGetValue(NotificationDeepLinkVariables.TargetId, out var targetId);
            variables.TryGetValue(NotificationDeepLinkVariables.ActionContext, out var actionContext);
            variables.TryGetValue(NotificationDeepLinkVariables.FundId, out var fundId);
            var deepLink = NotificationDeepLinkBuilder.Build(targetType, targetId, actionContext, fundId);
            if (deepLink is not null)
            {
                return (targetType, targetId, actionContext, deepLink);
            }
        }

        if (sourceEvent.Equals("investor.registered", StringComparison.OrdinalIgnoreCase) &&
            Guid.TryParse(sourceCorrelationId, out var investorId))
        {
            const string actionContext = "pending_review";
            return (
                NotificationDeepLinkVariables.TargetTypeInvestor,
                investorId.ToString("D"),
                actionContext,
                NotificationDeepLinkBuilder.Build(
                    NotificationDeepLinkVariables.TargetTypeInvestor,
                    investorId.ToString("D"),
                    actionContext));
        }

        if (sourceEvent.Equals("fund.certificate.request.status.changed", StringComparison.OrdinalIgnoreCase) &&
            TryParseCorrelationRequestId(sourceCorrelationId, out var requestId))
        {
            return (
                NotificationDeepLinkVariables.TargetTypeCertificateRequest,
                requestId.ToString("D"),
                "status_update",
                NotificationDeepLinkBuilder.Build(
                    NotificationDeepLinkVariables.TargetTypeCertificateRequest,
                    requestId.ToString("D"),
                    "status_update"));
        }

        return (null, null, null, null);
    }

    private static bool TryParseCorrelationRequestId(string correlationId, out Guid requestId)
    {
        requestId = default;
        var separator = correlationId.IndexOf(':');
        var idPart = separator >= 0 ? correlationId[..separator] : correlationId;
        return Guid.TryParse(idPart, out requestId);
    }

    private static Dictionary<string, string>? ParseVariables(string? variablesJson)
    {
        if (string.IsNullOrWhiteSpace(variablesJson))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Dictionary<string, string>>(variablesJson);
        }
        catch
        {
            return null;
        }
    }
}
