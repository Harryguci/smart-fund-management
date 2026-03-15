using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using PaymentService.Api.Models.Enums;
using PaymentService.Api.Services;

namespace PaymentService.Api.Endpoints;

public static class PaymentEndpoints
{
    public static void MapPaymentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/payments")
            .WithTags("Payments");

        group.MapPost("/deposit", async (
            [FromBody] PaymentRequestDto request,
            [FromServices] IPaymentIntegrationService paymentService) =>
        {
            try
            {
                var result = await paymentService.InitiateDepositAsync(request);
                return result.IsSuccess ? Results.Ok(result) : Results.BadRequest(result);
            }
            catch (Exception ex)
            {
                return Results.Problem(ex.Message);
            }
        })
        .WithName("InitiateDeposit");

        group.MapGet("/{transactionId:guid}", async (
            Guid transactionId,
            [FromServices] IPaymentIntegrationService paymentService) =>
        {
            var transaction = await paymentService.GetTransactionStatusAsync(transactionId);
            return transaction != null ? Results.Ok(transaction) : Results.NotFound();
        })
        .WithName("GetTransactionStatus");

        group.MapPost("/webhook/{provider}", async (
            string provider,
            HttpRequest request,
            [FromServices] IPaymentIntegrationService paymentService) =>
        {
            using var reader = new System.IO.StreamReader(request.Body);
            var payload = await reader.ReadToEndAsync();
            var signature = request.Headers["Stripe-Signature"].ToString(); // Depends on provider

            if (Enum.TryParse<PaymentProviderType>(provider, true, out var providerType))
            {
                await paymentService.ProcessWebhookAsync(providerType, payload, signature);
                return Results.Ok();
            }

            return Results.BadRequest("Invalid provider");
        })
        .WithName("ProcessWebhook");
    }
}
