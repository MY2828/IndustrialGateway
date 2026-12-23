using System;
using System.Collections.Generic;
using IndustrialGateway.Model.Contracts;
using IndustrialGateway.Model.Entities;

namespace IndustrialGateway.DAL.Collectors
{
    /// <summary>
    /// 模拟数据源：无需真实硬件即可跑通整条采集-入库-展示链路。
    /// </summary>
    public class SimulatedCollector : IDataSourceCollector
    {
        private DateTime _startedUtc;
        private readonly Random _random = new Random();

        public ProtocolType Protocol { get { return ProtocolType.Simulated; } }

        public void Open(DeviceConfig device)
        {
            _startedUtc = DateTime.UtcNow;
        }

        public IList<TelemetryPoint> Read(DeviceConfig device)
        {
            double t = (DateTime.UtcNow - _startedUtc).TotalSeconds;
            string deviceId = device.Id;
            string deviceName = device.Name;
            DateTime now = DateTime.UtcNow;

            return new List<TelemetryPoint>
            {
                MakePoint(deviceId, deviceName, "Temperature",
                    25.0 + 5.0 * Math.Sin(t / 10.0) + (_random.NextDouble() - 0.5) * 0.2,
                    GetUnit(device, "Temperature", "C"), now),
                MakePoint(deviceId, deviceName, "Pressure",
                    0.60 + 0.10 * Math.Cos(t / 15.0),
                    GetUnit(device, "Pressure", "MPa"), now),
                MakePoint(deviceId, deviceName, "Vibration",
                    1.20 + 0.30 * Math.Sin(t / 3.0),
                    GetUnit(device, "Vibration", "mm/s"), now)
            };
        }

        private static string GetUnit(DeviceConfig device, string point, string fallback)
        {
            string unit;
            return device.Units != null && device.Units.TryGetValue(point, out unit) ? unit : fallback;
        }

        private static TelemetryPoint MakePoint(string id, string name, string point, double value, string unit, DateTime ts)
        {
            return new TelemetryPoint
            {
                DeviceId = id,
                DeviceName = name,
                PointName = point,
                Value = Math.Round(value, 3),
                Unit = unit,
                Quality = "Good",
                TimestampUtc = ts
            };
        }

        public void Close() { }
        public void Dispose() { Close(); }
    }
}
