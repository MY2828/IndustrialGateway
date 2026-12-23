using System;
using System.Collections.Generic;

namespace IndustrialGateway.Model.Entities
{
    /// <summary>
    /// 采集服务当前状态快照，供 Web API 与 WinForms 界面读取。
    /// </summary>
    public class GatewayStatus
    {
        public string GatewayId { get; set; }
        public DateTime StartedAtUtc { get; set; }
        public bool Running { get; set; }
        public string DatabaseMode { get; set; }
        public int TotalPointsCollected { get; set; }
        public int ErrorCount { get; set; }
        public List<DeviceRuntimeStatus> Devices { get; set; }

        public GatewayStatus()
        {
            Devices = new List<DeviceRuntimeStatus>();
            StartedAtUtc = DateTime.UtcNow;
        }
    }

    public class DeviceRuntimeStatus
    {
        public string DeviceId { get; set; }
        public string DeviceName { get; set; }
        public string Protocol { get; set; }
        public bool Enabled { get; set; }
        public DateTime? LastSuccessUtc { get; set; }
        public string LastError { get; set; }
        public int SuccessCount { get; set; }
    }
}
