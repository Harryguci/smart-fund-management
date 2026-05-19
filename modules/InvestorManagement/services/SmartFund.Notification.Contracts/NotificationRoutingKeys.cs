namespace SmartFund.Notification.Contracts;

public static class NotificationExchanges
{
    public const string FundBalance = "SFMS.FundBalance";
    public const string Payments = "SFMS.Payments";
    public const string AiIntelligence = "SFMS.AIIntelligence";
    public const string InvestorManagement = "SFMS.InvestorManagement";
    public const string MarketData = "SFMS.MarketData";
}

public static class NotificationRoutingKeys
{
    public const string CertificateStatusChangedPrefix = "fund.certificate.request.status.changed";
    public static string CertificateStatusChanged(string status) =>
        $"{CertificateStatusChangedPrefix}.{status.Trim().ToLowerInvariant()}";

    public const string NavCalculatedPrefix = "fund.nav.calculated";
    public static string NavCalculated(string fundId) =>
        $"{NavCalculatedPrefix}.{fundId.Trim()}";

    public const string NavReportPublished = "fund.nav.report.published";
    public const string RecommendationRunCompleted = "ai.recommendations.run.completed";
    public const string PaymentDepositConfirmed = "payments.deposit.confirmed";
    public const string PaymentWithdrawConfirmed = "payments.withdraw.confirmed";
    public const string EkycStatusChanged = "ekyc.status.changed";
    public const string ComplianceReviewCompleted = "compliance.review.completed";
    public const string SpecialistRegistrationApproved = "specialist.registration.approved";
    public const string InvestorStatusChanged = "investor.status.changed";
}
