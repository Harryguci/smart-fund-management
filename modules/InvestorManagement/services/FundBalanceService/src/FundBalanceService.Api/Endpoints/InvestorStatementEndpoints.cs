using System.Globalization;
using System.Security.Claims;
using FundBalanceService.Api.Contracts;
using FundBalanceService.Api.Infrastructure;
using FundBalanceService.Api.Services;

namespace FundBalanceService.Api;

public class InvestorStatementData
{
    public string InvestorId { get; set; } = string.Empty;
    public string InvestorName { get; set; } = string.Empty;
    public string InvestorEmail { get; set; } = string.Empty;
    public DateTimeOffset GeneratedAt { get; set; }
    public List<InvestorFundPosition> Positions { get; set; } = new();
    public List<InvestorTransactionEntry> Transactions { get; set; } = new();
    public decimal TotalPortfolioValue { get; set; }
    public decimal TotalUnits { get; set; }
}

public class InvestorFundPosition
{
    public string FundId { get; set; } = string.Empty;
    public string FundName { get; set; } = string.Empty;
    public decimal Units { get; set; }
    public decimal NavPerUnit { get; set; }
    public decimal MarketValue { get; set; }
    public decimal OwnershipPercent { get; set; }
}

public class InvestorTransactionEntry
{
    public string FundId { get; set; } = string.Empty;
    public string FundName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty; // Đăng ký mua / Mua lại
    public decimal Units { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public DateTimeOffset OccurredAt { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? ReferenceId { get; set; }
}

public static class InvestorStatementEndpoints
{
    public static IEndpointRouteBuilder MapInvestorStatementEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/investor")
            .WithTags("Investor")
            .RequireAuthorization();

        group.MapGet("/statement/export", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            var investorId = httpContext.User.FindFirstValue("sub")
                          ?? httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(investorId))
                return Results.Problem("Không tìm thấy danh tính nhà đầu tư trong token.", statusCode: 400);

            var email = httpContext.User.FindFirstValue("email")
                     ?? httpContext.User.FindFirstValue(ClaimTypes.Email)
                     ?? "";
            var name = httpContext.User.FindFirstValue("name")
                    ?? httpContext.User.FindFirstValue(ClaimTypes.Name)
                    ?? email;

            var q = httpContext.Request.Query;
            var format = (q["format"].FirstOrDefault() ?? "pdf").ToLowerInvariant();

            if (!Guid.TryParse(investorId, out var investorGuid))
                return Results.Problem("Mã nhà đầu tư không hợp lệ.", statusCode: 400);

            // Lấy vị thế quỹ cho nhà đầu tư này
            var positions = await repo.GetInvestorCertificatePositionsAllFundsAsync(investorGuid, ct);
            // Lấy tóm tắt quỹ cho dữ liệu NAV
            var fundSummaries = await repo.GetFundSummariesAsync(ct);
            var fundDict = fundSummaries.ToDictionary(f => f.FundId, f => f, StringComparer.OrdinalIgnoreCase);

            var statement = new InvestorStatementData
            {
                InvestorId = investorId,
                InvestorName = name,
                InvestorEmail = email,
                GeneratedAt = DateTimeOffset.UtcNow
            };

            decimal totalValue = 0;
            decimal totalUnits = 0;

            foreach (var pos in positions)
            {
                fundDict.TryGetValue(pos.FundId ?? "", out var fundSummary);
                var nav = fundSummary?.Nav ?? 0;
                var mktValue = pos.UnitsBalance * nav;
                totalValue += mktValue;
                totalUnits += pos.UnitsBalance;

                statement.Positions.Add(new InvestorFundPosition
                {
                    FundId = pos.FundId ?? "",
                    FundName = fundSummary?.Name ?? pos.FundId ?? "",
                    Units = pos.UnitsBalance,
                    NavPerUnit = nav,
                    MarketValue = mktValue,
                    OwnershipPercent = pos.OwnershipPercentage
                });
            }

            statement.TotalPortfolioValue = totalValue;
            statement.TotalUnits = totalUnits;

            // Ánh xạ biến động sang các dòng giao dịch (lấy theo từng quỹ)
            foreach (var pos in positions)
            {
                var movements = await repo.GetInvestorCertificateMovementsAsync(
                    investorGuid, pos.FundId, 1, 200, ct);
                foreach (var m in movements)
                {
                    fundDict.TryGetValue(m.FundId ?? "", out var fundSummary);
                    statement.Transactions.Add(new InvestorTransactionEntry
                    {
                        FundId = m.FundId ?? "",
                        FundName = fundSummary?.Name ?? m.FundId ?? "",
                        Type = m.Type switch
                        {
                            CertificateMovementType.Issuance => "Đăng ký mua",
                            CertificateMovementType.Redemption => "Mua lại",
                            _ => m.Type.ToString()
                        },
                        Units = m.Units,
                        Amount = m.Amount,
                        Currency = m.Currency ?? "VND",
                        OccurredAt = m.OccurredAtUtc,
                        Status = "Hoàn thành",
                        ReferenceId = m.ReferenceId
                    });
                }
            }

            // Mặc định: PDF
            var pdfBytes = InvestorStatementPdfRenderer.Render(statement);
            return Results.File(pdfBytes, "application/pdf",
                $"SmartFund_SaoKe_{investorId[..Math.Min(8, investorId.Length)]}_{DateTime.UtcNow:yyyyMMdd}.pdf");
        })
        .WithName("ExportInvestorStatement");

        return routes;
    }
}
