using System;
using System.Collections.Generic;
using System.IO;
using IndustrialGateway.Model.Contracts;
using IndustrialGateway.Model.Entities;
using Newtonsoft.Json;

namespace IndustrialGateway.BLL.Services
{
    /// <summary>
    /// Web API 侧只读门面：与采集服务通过共享目录 latest.json 和 SQL Server 解耦。
    /// </summary>
    public class ReadOnlyTelemetryFacade
    {
        private readonly string _dataDir;
        private readonly ITelemetryRepository _repository;
        private readonly DeviceConfigProvider _configProvider = new DeviceConfigProvider();

        public ReadOnlyTelemetryFacade(string dataDir, ITelemetryRepository repository)
        {
            _dataDir = string.IsNullOrWhiteSpace(dataDir) ? "data" : dataDir;
            _repository = repository;
        }

        public static ReadOnlyTelemetryFacade Create()
        {
            string dataDir = Environment.GetEnvironmentVariable("GATEWAY__DATA_DIR");
            string mode;
            string message;
            var service = GatewayRuntime.Create(out mode, out message);
            var facade = new ReadOnlyTelemetryFacade(dataDir, service.Repository);
            service.Dispose();
            return facade;
        }

        public object GetHealth()
        {
            return new
            {
                status = "ok",
                gateway = Environment.GetEnvironmentVariable("GATEWAY__ID") ?? "IndustrialGateway",
                database = _repository != null ? _repository.ModeName : "none",
                timeUtc = DateTime.UtcNow
            };
        }

        public IList<DeviceConfig> GetDevices()
        {
            return _configProvider.Load().Devices;
        }

        public IList<TelemetryPoint> GetLatest()
        {
            string path = Path.Combine(_dataDir, "latest.json");
            if (!File.Exists(path)) return new List<TelemetryPoint>();
            try
            {
                return JsonConvert.DeserializeObject<List<TelemetryPoint>>(File.ReadAllText(path))
                    ?? new List<TelemetryPoint>();
            }
            catch (Exception)
            {
                return new List<TelemetryPoint>();
            }
        }

        public IList<TelemetryRecord> QueryHistory(string deviceId, int top, int recentMinutes)
        {
            if (top <= 0) top = 100;
            if (top > 5000) top = 5000;
            if (recentMinutes <= 0) recentMinutes = 60;
            DateTime toUtc = DateTime.UtcNow;
            DateTime fromUtc = toUtc.AddMinutes(-recentMinutes);
            if (_repository == null) return new List<TelemetryRecord>();
            return _repository.Query(deviceId, fromUtc, toUtc, top);
        }
    }
}
