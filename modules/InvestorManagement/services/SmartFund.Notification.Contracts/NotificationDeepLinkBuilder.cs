namespace SmartFund.Notification.Contracts;

public static class NotificationDeepLinkBuilder
{
    public static string? Build(string? targetType, string? targetId, string? actionContext, string? fundId = null)
    {
        if (string.IsNullOrWhiteSpace(targetType) || string.IsNullOrWhiteSpace(targetId))
        {
            return null;
        }

        var ctx = string.IsNullOrWhiteSpace(actionContext) ? "" : $"&actionContext={Uri.EscapeDataString(actionContext)}";
        var from = "fromNotification=1";

        return targetType switch
        {
            NotificationDeepLinkVariables.TargetTypeInvestor =>
                $"/admin/investors/{targetId}?{from}{ctx}",
            NotificationDeepLinkVariables.TargetTypeCertificateRequest =>
                $"/admin/funds/certificates?requestId={Uri.EscapeDataString(targetId)}&{from}{ctx}",
            NotificationDeepLinkVariables.TargetTypeNavRun when !string.IsNullOrWhiteSpace(fundId) =>
                $"/admin/funds/{Uri.EscapeDataString(fundId)}/nav?{from}{ctx}",
            NotificationDeepLinkVariables.TargetTypeNavRun =>
                $"/admin/funds?{from}{ctx}",
            NotificationDeepLinkVariables.TargetTypeRecommendationRun =>
                $"/admin/ai/forecast?runId={Uri.EscapeDataString(targetId)}&{from}{ctx}",
            NotificationDeepLinkVariables.TargetTypeNavReport =>
                $"/admin/funds/nav-reports?reportId={Uri.EscapeDataString(targetId)}&{from}{ctx}",
            _ => null
        };
    }

    public static Dictionary<string, string> ForInvestor(Guid investorId, string actionContext) =>
        new()
        {
            [NotificationDeepLinkVariables.TargetType] = NotificationDeepLinkVariables.TargetTypeInvestor,
            [NotificationDeepLinkVariables.TargetId] = investorId.ToString("D"),
            [NotificationDeepLinkVariables.ActionContext] = actionContext
        };

    public static Dictionary<string, string> ForCertificateRequest(Guid requestId, string actionContext) =>
        new()
        {
            [NotificationDeepLinkVariables.TargetType] = NotificationDeepLinkVariables.TargetTypeCertificateRequest,
            [NotificationDeepLinkVariables.TargetId] = requestId.ToString("D"),
            [NotificationDeepLinkVariables.ActionContext] = actionContext
        };

    public static Dictionary<string, string> ForNavRun(string fundId, string calculationDate) =>
        new()
        {
            [NotificationDeepLinkVariables.TargetType] = NotificationDeepLinkVariables.TargetTypeNavRun,
            [NotificationDeepLinkVariables.TargetId] = calculationDate,
            [NotificationDeepLinkVariables.FundId] = fundId,
            [NotificationDeepLinkVariables.ActionContext] = "nav_calculated"
        };

    public static Dictionary<string, string> ForRecommendationRun(string runId) =>
        new()
        {
            [NotificationDeepLinkVariables.TargetType] = NotificationDeepLinkVariables.TargetTypeRecommendationRun,
            [NotificationDeepLinkVariables.TargetId] = runId,
            [NotificationDeepLinkVariables.ActionContext] = "run_completed"
        };
}
