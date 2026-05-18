using TradingService.Api.Contracts;
using TradingService.Api.Repositories;

namespace TradingService.Api;

public static class CertificateSettlementEndpoints
{
    public static IEndpointRouteBuilder MapCertificateSettlementEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/internal/trading")
            .WithTags("InternalTrading")
            .AllowAnonymous();

        group.MapPost("/certificate-settlements", async (
            CreateCertificateSettlementMoneyFlowRequest request,
            HttpContext httpContext,
            ITradingRepository repo,
            CancellationToken ct) =>
        {
            if (request.Amount <= 0)
            {
                return Results.BadRequest(new { error = "amount must be > 0" });
            }

            if (string.IsNullOrWhiteSpace(request.FundId) || string.IsNullOrWhiteSpace(request.SettlementKey))
            {
                return Results.BadRequest(new { error = "fundId and settlementKey are required" });
            }

            try
            {
                var actor = httpContext.Request.Headers.TryGetValue("X-Actor", out var actorHeader)
                    && !string.IsNullOrWhiteSpace(actorHeader)
                    ? actorHeader.ToString()
                    : "system";

                var created = await repo.CreateCertificateSettlementMoneyFlowAsync(request, actor, ct);
                return Results.Ok(created);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("CreateCertificateSettlementMoneyFlow");

        return routes;
    }
}
