using System.Globalization;
using System.Security.Claims;
using System.Security.Principal;
using FundBalanceService.Api.Contracts;
using FundBalanceService.Api.Infrastructure;
using Microsoft.AspNetCore.Authorization;

namespace FundBalanceService.Api;

public static class AdminFundsEndpoints
{
    public static IEndpointRouteBuilder MapAdminFundsEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/admin/funds")
            .WithTags("AdminFunds")
            .RequireAuthorization();

        group.MapGet("/summary", async (IFundReadRepository repo, CancellationToken ct) =>
        {
            var summaries = await repo.GetFundSummariesAsync(ct);
            return Results.Ok(summaries);
        })
        .WithName("GetAdminFundSummaries");

        group.MapGet("/{fundId}", async (string fundId, IFundReadRepository repo, CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(fundId))
            {
                return Results.BadRequest(new { error = "fundId is required." });
            }

            var fund = await repo.GetFundByIdAsync(fundId, includeDeleted: false, ct);
            return fund is null ? Results.NotFound() : Results.Ok(fund);
        })
        .WithName("GetAdminFundById");

        group.MapPost("/", async (
            HttpContext httpContext,
            CreateFundRequestDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var actorId = ResolveUserId(httpContext.User);
            if (actorId is null) return Results.Forbid();

            try
            {
                var created = await repo.CreateFundAsync(request, actorId.Value, ct);
                return Results.Created($"/api/admin/funds/{created.FundId}", created);
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
            {
                return Results.Conflict(new { error = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("CreateAdminFund");

        group.MapPut("/{fundId}", async (
            string fundId,
            HttpContext httpContext,
            UpdateFundRequestDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var actorId = ResolveUserId(httpContext.User);
            if (actorId is null) return Results.Forbid();
            if (string.IsNullOrWhiteSpace(fundId))
            {
                return Results.BadRequest(new { error = "fundId is required." });
            }

            try
            {
                var updated = await repo.UpdateFundAsync(fundId, request, actorId.Value, ct);
                return updated is null ? Results.NotFound() : Results.Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("UpdateAdminFund");

        group.MapDelete("/{fundId}", async (
            string fundId,
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var actorId = ResolveUserId(httpContext.User);
            if (actorId is null) return Results.Forbid();
            if (string.IsNullOrWhiteSpace(fundId))
            {
                return Results.BadRequest(new { error = "fundId is required." });
            }

            try
            {
                var deleted = await repo.SoftDeleteFundAsync(fundId, actorId.Value, ct);
                return deleted is null ? Results.NotFound() : Results.Ok(deleted);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("DeleteAdminFund");

        group.MapGet("/net-flows-overview", async (IFundReadRepository repo, CancellationToken ct) =>
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var overview = await repo.GetNetFlowsOverviewAsync(today, ct);
            return Results.Ok(overview);
        })
        .WithName("GetAdminNetFlowsOverview");

        group.MapGet("/flows", async (
            IFundReadRepository repo,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var query = BindFundFlowsQuery(httpContext.Request.Query);
            var flows = await repo.GetFundFlowsAsync(query, ct);
            return Results.Ok(flows);
        })
        .WithName("GetAdminFundFlows");

        group.MapPost("/valuation/preview", async (
            ValuationPreviewRequest request,
            HttpContext httpContext,
            IMarketDataClient marketData,
            RabbitMqPublisher publisher,
            IConfiguration config,
            CancellationToken ct) =>
        {
            if (string.IsNullOrWhiteSpace(request.FundId))
            {
                return Results.BadRequest(new { error = "fundId is required" });
            }

            if (request.Positions.Count == 0)
            {
                return Results.BadRequest(new { error = "positions is required" });
            }

            var symbols = request.Positions
                .Select(p => p.Symbol)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .ToList();

            var bearer = httpContext.Request.Headers.Authorization.ToString();
            var token = bearer.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
                ? bearer["Bearer ".Length..].Trim()
                : null;

            var quotes = await marketData.GetLatestQuotesAsync(symbols, token, ct);
            var quoteBySymbol = quotes.ToDictionary(q => q.Symbol.ToUpperInvariant(), StringComparer.OrdinalIgnoreCase);

            var asOf = DateTimeOffset.UtcNow;
            var maxAge = config.GetValue<int?>("MarketDataService:MaxQuoteAgeSeconds") ?? 10;

            var results = new List<ValuationPositionResultDto>(request.Positions.Count);
            decimal total = 0m;
            var usedStale = false;

            foreach (var pos in request.Positions)
            {
                var sym = (pos.Symbol ?? string.Empty).Trim().ToUpperInvariant();
                if (string.IsNullOrWhiteSpace(sym)) continue;

                if (!quoteBySymbol.TryGetValue(sym, out var q))
                {
                    continue;
                }

                var ageSeconds = (long)Math.Max(0, (asOf - q.TsUtc).TotalSeconds);
                var isStale = ageSeconds > maxAge;
                usedStale |= isStale;

                var value = pos.Quantity * q.LastPrice;
                total += value;

                results.Add(new ValuationPositionResultDto
                {
                    Symbol = sym,
                    Quantity = pos.Quantity,
                    Price = q.LastPrice,
                    Value = value,
                    TsUtc = q.TsUtc,
                    AgeSeconds = ageSeconds,
                    IsStale = isStale
                });
            }

            var response = new ValuationPreviewResponseDto
            {
                FundId = request.FundId,
                Currency = string.IsNullOrWhiteSpace(request.Currency) ? "USD" : request.Currency,
                AsOf = asOf,
                MaxQuoteAgeSeconds = maxAge,
                Positions = results,
                TotalValue = total,
                UsedStaleQuotes = usedStale
            };

            var evt = new NavCalculatedEvent
            {
                FundId = request.FundId,
                Currency = response.Currency,
                NavValue = response.TotalValue,
                AsOf = asOf,
                UsedStaleQuotes = usedStale
            };

            await publisher.PublishAsync($"fund.nav.calculated.{request.FundId}", evt, ct);

            return Results.Ok(response);
        })
        .WithName("PreviewFundValuation");

        group.MapPost("/certificates/requests", async (
            HttpContext httpContext,
            AdminCertificateRequestCreateDto request,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var operatorId = ResolveUserId(httpContext.User);
            if (operatorId is null) return Results.Forbid();
            if (request.Units <= 0 || request.Amount <= 0)
            {
                return Results.BadRequest(new { error = "Units and amount must be positive." });
            }

            var created = await repo.CreateCertificateRequestAsync(request, operatorId.Value, ct);
            return Results.Ok(created);
        })
        .WithName("CreateCertificateRequest");

        group.MapGet("/certificates/requests", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();

            var q = BindCertificateRequestsQuery(httpContext.Request.Query);
            var rows = await repo.GetCertificateRequestsAsync(q, ct);
            return Results.Ok(rows);
        })
        .WithName("GetCertificateRequests");

        group.MapPost("/certificates/requests/{requestId:guid}/approve", async (
            Guid requestId,
            HttpContext httpContext,
            AdminCertificateRequestDecisionDto decision,
            IFundReadRepository repo,
            RabbitMqPublisher publisher,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var operatorId = ResolveUserId(httpContext.User);
            if (operatorId is null) return Results.Forbid();

            try
            {
                var updated = await repo.ApproveCertificateRequestAsync(requestId, operatorId.Value, decision.Note, ct);
                if (updated is not null)
                {
                    await publisher.PublishAsync(
                        $"fund.certificate.request.status.changed.{requestId:N}",
                        new CertificateRequestStatusChangedEvent
                        {
                            RequestId = updated.RequestId,
                            InvestorId = updated.InvestorId,
                            FundId = updated.FundId,
                            Status = updated.Status.ToString(),
                            ReviewedBy = operatorId.Value,
                            Note = decision.Note,
                            OccurredAtUtc = DateTime.UtcNow
                        },
                        ct);
                }
                return updated is null ? Results.NotFound() : Results.Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("ApproveCertificateRequest");

        group.MapPost("/certificates/requests/{requestId:guid}/reject", async (
            Guid requestId,
            HttpContext httpContext,
            AdminCertificateRequestDecisionDto decision,
            IFundReadRepository repo,
            RabbitMqPublisher publisher,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var operatorId = ResolveUserId(httpContext.User);
            if (operatorId is null) return Results.Forbid();
            if (string.IsNullOrWhiteSpace(decision.Note))
            {
                return Results.BadRequest(new { error = "Rejection note is required." });
            }

            var updated = await repo.RejectCertificateRequestAsync(requestId, operatorId.Value, decision.Note.Trim(), ct);
            if (updated is not null)
            {
                await publisher.PublishAsync(
                    $"fund.certificate.request.status.changed.{requestId:N}",
                    new CertificateRequestStatusChangedEvent
                    {
                        RequestId = updated.RequestId,
                        InvestorId = updated.InvestorId,
                        FundId = updated.FundId,
                        Status = "Rejected",
                        ReviewedBy = operatorId.Value,
                        Note = decision.Note,
                        OccurredAtUtc = DateTime.UtcNow
                    },
                    ct);
            }
            return updated is null ? Results.NotFound() : Results.Ok(updated);
        })
        .WithName("RejectCertificateRequest");

        group.MapPost("/certificates/requests/{requestId:guid}/execute", async (
            Guid requestId,
            HttpContext httpContext,
            AdminCertificateRequestDecisionDto decision,
            IFundReadRepository repo,
            RabbitMqPublisher publisher,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var operatorId = ResolveUserId(httpContext.User);
            if (operatorId is null) return Results.Forbid();

            try
            {
                var updated = await repo.ExecuteCertificateRequestAsync(requestId, operatorId.Value, decision.Note, ct);
                if (updated is not null)
                {
                    await publisher.PublishAsync(
                        $"fund.certificate.request.status.changed.{requestId:N}",
                        new CertificateRequestStatusChangedEvent
                        {
                            RequestId = updated.RequestId,
                            InvestorId = updated.InvestorId,
                            FundId = updated.FundId,
                            Status = updated.Status.ToString(),
                            ReviewedBy = operatorId.Value,
                            Note = decision.Note,
                            OccurredAtUtc = DateTime.UtcNow
                        },
                        ct);
                }
                return updated is null ? Results.NotFound() : Results.Ok(updated);
            }
            catch (InvalidOperationException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        })
        .WithName("ExecuteCertificateRequest");

        group.MapGet("/certificates/positions", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var investorId = Guid.TryParse(httpContext.Request.Query["investorId"], out var parsed) ? parsed : Guid.Empty;
            if (investorId == Guid.Empty) return Results.BadRequest(new { error = "investorId is required." });
            var fundId = string.IsNullOrWhiteSpace(httpContext.Request.Query["fundId"])
                ? "default-fund"
                : httpContext.Request.Query["fundId"].ToString().Trim();
            var position = await repo.GetInvestorCertificatePositionForAdminAsync(investorId, fundId, ct);
            return Results.Ok(position);
        })
        .WithName("GetAdminCertificatePosition");

        group.MapGet("/certificates/movements", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var investorId = Guid.TryParse(httpContext.Request.Query["investorId"], out var parsed) ? parsed : Guid.Empty;
            if (investorId == Guid.Empty) return Results.BadRequest(new { error = "investorId is required." });
            var fundId = string.IsNullOrWhiteSpace(httpContext.Request.Query["fundId"])
                ? "default-fund"
                : httpContext.Request.Query["fundId"].ToString().Trim();
            var page = int.TryParse(httpContext.Request.Query["page"], out var parsedPage) ? parsedPage : 1;
            var pageSize = int.TryParse(httpContext.Request.Query["pageSize"], out var parsedPageSize) ? parsedPageSize : 20;
            var rows = await repo.GetInvestorCertificateMovementsForAdminAsync(investorId, fundId, page, pageSize, ct);
            return Results.Ok(rows);
        })
        .WithName("GetAdminCertificateMovements");

        group.MapGet("/certificates/cap-table", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var fundId = string.IsNullOrWhiteSpace(httpContext.Request.Query["fundId"])
                ? "default-fund"
                : httpContext.Request.Query["fundId"].ToString().Trim();
            var page = int.TryParse(httpContext.Request.Query["page"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var p)
                ? p
                : 1;
            var pageSize = int.TryParse(httpContext.Request.Query["pageSize"], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ps)
                ? ps
                : 50;
            var result = await repo.GetFundCertificateCapTableAsync(
                new FundCapTableQuery { FundId = fundId, Page = page, PageSize = pageSize },
                ct);
            return Results.Ok(result);
        })
        .WithName("GetFundCertificateCapTable");

        group.MapGet("/certificates/ledger-reconciliation", async (
            HttpContext httpContext,
            IFundReadRepository repo,
            CancellationToken ct) =>
        {
            if (!IsAdminOrSpecialist(httpContext.User)) return Results.Forbid();
            var raw = httpContext.Request.Query["fundId"].ToString();
            var fundId = string.IsNullOrWhiteSpace(raw) ? null : raw.Trim();
            var rows = await repo.GetCertificateLedgerReconciliationAsync(fundId, ct);
            return Results.Ok(rows);
        })
        .WithName("GetCertificateLedgerReconciliation");

        return routes;
    }

    private static FundFlowsQuery BindFundFlowsQuery(IQueryCollection query)
    {
        DateOnly? ParseDate(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d)
                ? d
                : null;
        }

        int ParseInt(string? value, int defaultValue)
        {
            return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i)
                ? i
                : defaultValue;
        }

        return new FundFlowsQuery
        {
            FromDate = ParseDate(query["fromDate"]),
            ToDate = ParseDate(query["toDate"]),
            FundId = query["fundId"],
            TransactionType = query["transactionType"],
            Channel = query["channel"],
            Page = ParseInt(query["page"], 1),
            PageSize = ParseInt(query["pageSize"], 100)
        };
    }

    private static AdminCertificateRequestsQuery BindCertificateRequestsQuery(IQueryCollection query)
    {
        int ParseInt(string? value, int defaultValue)
            => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ? i : defaultValue;

        CertificateRequestStatus? status = Enum.TryParse<CertificateRequestStatus>(query["status"], true, out var parsedStatus)
            ? parsedStatus
            : null;
        Guid? investorId = Guid.TryParse(query["investorId"], out var parsedInvestorId) ? parsedInvestorId : null;
        var fundId = string.IsNullOrWhiteSpace(query["fundId"]) ? null : query["fundId"].ToString().Trim();

        return new AdminCertificateRequestsQuery
        {
            Status = status,
            InvestorId = investorId,
            FundId = fundId,
            Page = ParseInt(query["page"], 1),
            PageSize = ParseInt(query["pageSize"], 20)
        };
    }

    private static Guid? ResolveUserId(ClaimsPrincipal user)
    {
        var claim = user.FindFirst("sub")?.Value ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(claim, out var userId) ? userId : null;
    }

    private static readonly HashSet<string> CertificateAdminRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin",
        "specialist",
        "FinanceSpecialist",
        "Backoffice",
        "Account"
    };

    private static bool IsAdminOrSpecialist(ClaimsPrincipal user)
    {
        static IEnumerable<string> EnumerateRoleClaims(IPrincipal principal)
        {
            if (principal is not ClaimsPrincipal claimsPrincipal) yield break;
            foreach (var claim in claimsPrincipal.Claims)
            {
                if (claim.Type is ClaimTypes.Role or "role" or "roles")
                {
                    yield return claim.Value;
                }
            }
        }

        return CertificateAdminRoles.Any(role => user.IsInRole(role))
            || EnumerateRoleClaims(user).Any(role => CertificateAdminRoles.Contains(role));
    }
}

