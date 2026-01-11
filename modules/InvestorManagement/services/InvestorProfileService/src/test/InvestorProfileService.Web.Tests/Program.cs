using Microsoft.AspNetCore.Builder;
using InvestorProfileService;
using Volo.Abp.AspNetCore.TestBase;

var builder = WebApplication.CreateBuilder();
builder.Environment.ContentRootPath = GetWebProjectContentRootPathHelper.Get("InvestorProfileService.Web.csproj"); 
await builder.RunAbpModuleAsync<InvestorProfileServiceWebTestModule>(applicationName: "InvestorProfileService.Web");

public partial class Program
{
}
