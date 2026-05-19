namespace PaymentService.Api.Services;

public sealed class InvestorProfileValidationResult
{
    public bool IsValid { get; init; }
    public string? ErrorMessage { get; init; }
    public Guid? UserId { get; init; }
}

public interface IInvestorProfileValidator
{
    Task<InvestorProfileValidationResult> ValidateForDepositAsync(Guid investorUserId, CancellationToken cancellationToken = default);
}
