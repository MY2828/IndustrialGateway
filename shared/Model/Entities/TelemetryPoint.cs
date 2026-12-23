using System;

namespace IndustrialGateway.Model.Entities
{
    /// <summary>
    /// 一次采集得到的单个点位数据（内存传输对象）。
    /// </summary>
    public class TelemetryPoint
    {
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public string PointName { get; set; }
        public double Value { get; set; }
        public string Unit { get; set; }
        public string Quality { get; set; }
        public DateTime TimestampUtc { get; set; }

        public TelemetryPoint()
        {
            Quality = "Good";
            TimestampUtc = DateTime.UtcNow;
        }
    }
}
