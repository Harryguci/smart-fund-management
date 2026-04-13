using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Configuration;

namespace InvestorProfileService.Web.Registration;

public class InternalRegistrationApiKeyFilter : IAsyncAuthorizationFilter
{
    private readonly IConfiguration _configuration;

    public InternalRegistrationApiKeyFilter(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var expected = _configuration["Registration:InternalApiKey"];
        if (string.IsNullOrWhiteSpace(expected))
        {
            context.Result = new StatusCodeResult(503);
            return Task.CompletedTask;
        }

        var provided = context.HttpContext.Request.Headers["X-Internal-Api-Key"].FirstOrDefault();
        if (!string.Equals(provided, expected, System.StringComparison.Ordinal))
        {
            context.Result = new UnauthorizedResult();
        }

        return Task.CompletedTask;
    }
}
