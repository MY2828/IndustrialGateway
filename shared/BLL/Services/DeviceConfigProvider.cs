using System;
using System.Collections.Generic;
using System.IO;
using IndustrialGateway.Model.Entities;
using Newtonsoft.Json;

namespace IndustrialGateway.BLL.Services
{
    /// <summary>
    /// 设备配置提供者：优先级 DEVICES__JSON 环境变量 > GATEWAY__DEVICES_FILE 指向的文件 > 默认 devices.json。
    /// </summary>
    public class DeviceConfigProvider
    {
        public class GatewayConfigFile
        {
            public string GatewayId { get; set; }
            public List<DeviceConfig> Devices { get; set; }
        }

        public GatewayConfigFile Load()
        {
            string json = Environment.GetEnvironmentVariable("DEVICES__JSON");
            if (string.IsNullOrWhiteSpace(json))
            {
                string path = Environment.GetEnvironmentVariable("GATEWAY__DEVICES_FILE");
                if (string.IsNullOrWhiteSpace(path)) path = "devices.json";
                if (!File.Exists(path))
                {
                    path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "devices.json");
                }
                if (File.Exists(path))
                    json = File.ReadAllText(path);
            }

            if (!string.IsNullOrWhiteSpace(json))
            {
                var config = JsonConvert.DeserializeObject<GatewayConfigFile>(json);
                if (config != null && config.Devices != null)
                {
                    if (string.IsNullOrWhiteSpace(config.GatewayId)) config.GatewayId = Environment.MachineName;
                    return config;
                }
            }

            return new GatewayConfigFile
            {
                GatewayId = Environment.MachineName,
                Devices = new List<DeviceConfig>
                {
                    new DeviceConfig
                    {
                        Id = "SIM-01",
                        Name = "模拟产线设备",
                        Protocol = ProtocolType.Simulated,
                        Enabled = true,
                        IntervalMs = 1000
                    }
                }
            };
        }
    }
}
