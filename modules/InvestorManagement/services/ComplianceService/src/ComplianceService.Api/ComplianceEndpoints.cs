using ComplianceService.Api.Contracts;
using ComplianceService.Api.Infrastructure;

namespace ComplianceService.Api;

public static class ComplianceEndpoints
{
    public static IEndpointRouteBuilder MapComplianceEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/compliance")
            .WithTags("Compliance");

        group.MapPost("/validate-trade", async (
            ComplianceValidationRequestDto request,
            IComplianceTradeValidator validator,
            CancellationToken ct) =>
        {
            var result = await validator.ValidateAsync(request, ct);
            return Results.Ok(result);
        })
        .AllowAnonymous()
        .WithName("ValidateTradeCompliance");

        return routes;
    }
}
