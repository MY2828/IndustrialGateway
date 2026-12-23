using System;

namespace IndustrialGateway.Model.Entities
{
    /// <summary>
    /// 持久化到 SQL Server 的遥测记录，对应表 TelemetryRecords。
    /// </summary>
    public class TelemetryRecord
    {
        public long Id { get; set; }
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public string PointName { get; set; }
        public double Value { get; set; }
        public string Unit { get; set; }
        public string Quality { get; set; }
        public DateTime TimestampUtc { get; set; }
    }
}
