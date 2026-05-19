using System;
using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using PaymentService.Api.Auth;
using PaymentService.Api.Models.Enums;
using PaymentService.Api.Services;

namespace PaymentService.Api.Endpoints;

public static class PaymentEndpoints
{
    public sealed class ManualDepositReviewRequest
    {
        public string? ReviewNote { get; set; }
        public string? EvidenceReference { get; set; }
    }

    public static void MapPaymentEndpoints(this WebApplication app)
    {
        // Keep service routes under /api/payments because API Gateway already rewrites
        // /api/payments/v1/* -> /api/payments/* before forwarding.
        var group = app.MapGroup("/api/payments")
            .WithTags("Payments");

        group.MapPost("/deposit", async (
            [FromBody] PaymentRequestDto request,
            HttpContext httpContext,
            [FromServices] IPaymentIntegrationService paymentService) =>
        {
            try
            {
                if (!httpContext.User.Identity?.IsAuthenticated ?? true)
                {
                    return Results.Unauthorized();
                }

                var userIdClaim =
                    httpContext.User.FindFirst("sub")?.Value ??
                    httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (!Guid.TryParse(userIdClaim, out var currentUserId) || currentUserId != request.InvestorId)
                {
                    return Results.Forbid();
                }

                var result = await paymentService.InitiateDepositAsync(request);
                return result.IsSuccess ? Results.Ok(result) : Results.BadRequest(result);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("InitiateDeposit")
        .RequireAuthorization();

        group.MapGet("/{transactionId:guid}", async (
            Guid transactionId,
            HttpContext httpContext,
            [FromServices] IPaymentIntegrationService paymentService) =>
        {
            if (!httpContext.User.Identity?.IsAuthenticated ?? true)
            {
                return Results.Unauthorized();
            }

            var transaction = await paymentService.GetTransactionStatusAsync(transactionId);
            if (transaction is null)
            {
                return Results.NotFound();
            }

            if (PaymentAuthRoles.IsFinanceStaff(httpContext.User))
            {
                return Results.Ok(transaction);
            }

            var userIdClaim =
                httpContext.User.FindFirst("sub")?.Value ??
                httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(userIdClaim, out var currentUserId) || transaction.InvestorId != currentUserId)
            {
                return Results.Forbid();
            }

            return Results.Ok(transaction);
        })
        .WithName("GetTransactionStatus")
        .RequireAuthorization();

        group.MapGet("/my/deposits", async (
            HttpContext httpContext,
            [FromQuery] PaymentStatus? status,
            [FromQuery] DateTime? fromUtc,
            [FromQuery] DateTime? toUtc,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            [FromServices] IPaymentIntegrationService paymentService) =>
        {
            if (!httpContext.User.Identity?.IsAuthenticated ?? true)
            {
                return Results.Unauthorized();
            }

            var userIdClaim =
                httpContext.User.FindFirst("sub")?.Value ??
                httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(userIdClaim, out var currentUserId))
            {
                return Results.Forbid();
            }

            var transactions = await paymentService.GetInvestorDepositsAsync(
                currentUserId,
                status,
                fromUtc,
                toUtc,
                page ?? 1,
                pageSize ?? 20);

            return Results.Ok(transactions);
        })
        .WithName("GetMyDeposits")
        .RequireAuthorization();

        group.MapPost("/webhook/{provider}", async (
            string provider,
            HttpRequest request,
            ILogger<Program> logger,
            [FromServices] IPaymentIntegrationService paymentService) =>
        {
            using var reader = new StreamReader(request.Body);
            var payload = await reader.ReadToEndAsync();
            var signature = ResolveWebhookSignature(request, provider);

            logger.LogInformation(
                "Payment webhook received for provider {Provider}, payload length {Length}",
                provider,
                payload.Length);

            if (!Enum.TryParse<PaymentProviderType>(provider, true, out var providerType))
            {
                return Results.BadRequest("Invalid provider");
            }

            var accepted = await paymentService.ProcessWebhookAsync(providerType, payload, signature);
            return accepted ? Results.Ok() : Results.Unauthorized();
        })
        .WithName("ProcessWebhook")
        .AllowAnonymous();

        group.MapPost("/{transactionId:guid}/sync", async (
            Guid transactionId,
            HttpContext httpContext,
            [FromServices] IPaymentIntegrationService paymentService) =>
        {
            if (!httpContext.User.Identity?.IsAuthenticated ?? true)
            {
                return Results.Unauthorized();
            }

            var userIdClaim =
                httpContext.User.FindFirst("sub")?.Value ??
                httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(userIdClaim, out var currentUserId))
            {
                return Results.Forbid();
            }

            var transaction = await paymentService.SyncDepositAsync(transactionId, currentUserId);
            return transaction is null ? Results.NotFound() : Results.Ok(transaction);
        })
        .WithName("SyncDeposit")
        .RequireAuthorization();

        group.MapPost("/{transactionId:guid}/replay-wallet-credit", async (
            Guid transactionId,
            HttpContext httpContext,
            [FromServices] IPaymentIntegrationService paymentService) =>
        {
            if (!httpContext.User.Identity?.IsAuthenticated ?? true)
            {
                return Results.Unauthorized();
            }

            var userIdClaim =
                httpContext.User.FindFirst("sub")?.Value ??
                httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(userIdClaim, out var currentUserId))
            {
                return Results.Forbid();
            }

            var replayed = await paymentService.ReplayWalletCreditAsync(transactionId, currentUserId);
            return replayed ? Results.Ok() : Results.BadRequest(new { error = "Deposit is not completed or not found." });
        })
        .WithName("ReplayWalletCredit")
        .RequireAuthorization();

        if (app.Environment.IsDevelopment())
        {
            group.MapPost("/test/complete/{transactionId:guid}", async (
                Guid transactionId,
                [FromServices] IPaymentIntegrationService paymentService) =>
            {
                var tx = await paymentService.CompleteDepositForTestingAsync(transactionId);
                return tx is null ? Results.NotFound() : Results.Ok(tx);
            })
            .WithName("CompleteDepositForTesting");
        }

        var adminGroup = group.MapGroup("/admin")
            .RequireAuthorization("SpecialistOnly");

        async Task<IResult> GetPendingReviewDeposits(int? limit, IPaymentIntegrationService paymentService)
        {
            var pending = await paymentService.GetPendingManualDepositsAsync(limit ?? 50);
            return Results.Ok(pending);
        }

        adminGroup.MapGet("/manual-deposits/pending", GetPendingReviewDeposits)
            .WithName("GetPendingManualDeposits");

        adminGroup.MapGet("/deposits/pending-review", GetPendingReviewDeposits)
            .WithName("GetPendingReviewDeposits");

        async Task<IResult> GetAdminDepositHistory(
            PaymentStatus? status,
            string? depositFlow,
            DateTime? fromUtc,
            DateTime? toUtc,
            int? page,
            int? pageSize,
            IPaymentIntegrationService paymentService)
        {
            var history = await paymentService.GetAdminDepositsAsync(
                status,
                depositFlow,
                fromUtc,
                toUtc,
                page ?? 1,
                pageSize ?? 50);
            return Results.Ok(history);
        }

        adminGroup.MapGet("/deposits/history", async (
            [FromQuery] PaymentStatus? status,
            [FromQuery] string? depositFlow,
            [FromQuery] DateTime? fromUtc,
            [FromQuery] DateTime? toUtc,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            [FromServices] IPaymentIntegrationService paymentService) =>
            await GetAdminDepositHistory(status, depositFlow, fromUtc, toUtc, page, pageSize, paymentService))
        .WithName("GetAdminDepositHistory");

        adminGroup.MapGet("/manual-deposits/history", async (
            [FromQuery] PaymentStatus? status,
            [FromQuery] string? depositFlow,
            [FromQuery] DateTime? fromUtc,
            [FromQuery] DateTime? toUtc,
            [FromQuery] int? page,
            [FromQuery] int? pageSize,
            [FromServices] IPaymentIntegrationService paymentService) =>
            await GetAdminDepositHistory(status, depositFlow, fromUtc, toUtc, page, pageSize, paymentService))
        .WithName("GetAdminDepositHistoryAlias");

        adminGroup.MapPost("/deposits/offline", async (
            [FromBody] RecordOfflineDepositDto request,
            HttpContext httpContext,
            [FromServices] IPaymentIntegrationService paymentService) =>
        {
            var specialistIdClaim =
                httpContext.User.FindFirst("sub")?.Value ??
                httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(specialistIdClaim, out var specialistId))
            {
                return Results.BadRequest(new { error = "Unable to resolve specialist identity." });
            }

            try
            {
                var tx = await paymentService.RecordOfflineDepositAsync(request, specialistId);
                return Results.Ok(tx);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("RecordOfflineDeposit");

        adminGroup.MapPost("/manual-deposits/{transactionId:guid}/confirm", async (
            Guid transactionId,
            [FromBody] ManualDepositReviewRequest request,
            HttpContext httpContext,
            [FromServices] IPaymentIntegrationService paymentService) =>
        {
            var specialistIdClaim =
                httpContext.User.FindFirst("sub")?.Value ??
                httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(specialistIdClaim, out var specialistId))
            {
                return Results.BadRequest("Unable to resolve specialist identity.");
            }

            try
            {
                var tx = await paymentService.ConfirmManualDepositAsync(
                    transactionId,
                    specialistId,
                    request.ReviewNote,
                    request.EvidenceReference);
                return tx is null ? Results.NotFound() : Results.Ok(tx);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("ConfirmManualDeposit");

        adminGroup.MapPost("/manual-deposits/{transactionId:guid}/reject", async (
            Guid transactionId,
            [FromBody] ManualDepositReviewRequest request,
            HttpContext httpContext,
            [FromServices] IPaymentIntegrationService paymentService) =>
        {
            var specialistIdClaim =
                httpContext.User.FindFirst("sub")?.Value ??
                httpContext.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(specialistIdClaim, out var specialistId))
            {
                return Results.BadRequest("Unable to resolve specialist identity.");
            }

            try
            {
                var tx = await paymentService.RejectManualDepositAsync(
                    transactionId,
                    specialistId,
                    request.ReviewNote,
                    request.EvidenceReference);
                return tx is null ? Results.NotFound() : Results.Ok(tx);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("RejectManualDeposit");
    }

    private static string ResolveWebhookSignature(HttpRequest request, string provider)
    {
        if (string.Equals(provider, "PayOS", StringComparison.OrdinalIgnoreCase))
        {
            return request.Headers["x-payos-signature"].FirstOrDefault()
                ?? request.Headers["X-PayOS-Signature"].FirstOrDefault()
                ?? string.Empty;
        }

        if (string.Equals(provider, "Stripe", StringComparison.OrdinalIgnoreCase))
        {
            return request.Headers["Stripe-Signature"].FirstOrDefault() ?? string.Empty;
        }

        return request.Headers["X-Signature"].FirstOrDefault() ?? string.Empty;
    }
}
