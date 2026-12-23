using System.Collections.Generic;
using System.Web.Http;
using IndustrialGateway.BLL.Services;
using IndustrialGateway.Model.Entities;

namespace IndustrialGateway.WebApi.Controllers
{
    public class HealthController : ApiController
    {
        private static readonly ReadOnlyTelemetryFacade Facade = ReadOnlyTelemetryFacade.Create();

        [HttpGet, Route("health")]
        public object Get()
        {
            return Facade.GetHealth();
        }
    }

    public class DevicesController : ApiController
    {
        private static readonly ReadOnlyTelemetryFacade Facade = ReadOnlyTelemetryFacade.Create();

        [HttpGet, Route("api/devices")]
        public IList<DeviceConfig> Get()
        {
            return Facade.GetDevices();
        }
    }

    public class TelemetryController : ApiController
    {
        private static readonly ReadOnlyTelemetryFacade Facade = ReadOnlyTelemetryFacade.Create();

        [HttpGet, Route("api/telemetry/latest")]
        public IList<TelemetryPoint> Latest()
        {
            return Facade.GetLatest();
        }

        [HttpGet, Route("api/telemetry/history")]
        public IList<TelemetryRecord> History(string deviceId = null, int top = 100, int recentMinutes = 60)
        {
            return Facade.QueryHistory(deviceId, top, recentMinutes);
        }
    }
}
