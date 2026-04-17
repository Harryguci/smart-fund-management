using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarketDataService.Api.Realtime
{
    [ApiController]
    [Route("api/internal/metrics")]
    [Authorize(Policy = "FinanceAdminOnly")]
    public class MetricsController : ControllerBase
    {
        private readonly RealtimeMetrics _metrics;

        public MetricsController(RealtimeMetrics metrics)
        {
            _metrics = metrics;
        }

        [HttpGet("realtime")]
        public IActionResult GetRealtimeMetrics()
        {
            var snapshot = _metrics.GetSnapshot();
            return Ok(snapshot);
        }
    }
}
