using System.Collections.Generic;

namespace IndustrialGateway.Model.Entities
{
    /// <summary>
    /// 单台设备的采集配置，对应 config/devices.json 中的一个条目。
    /// </summary>
    public class DeviceConfig
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public ProtocolType Protocol { get; set; }
        public bool Enabled { get; set; }
        public int IntervalMs { get; set; }

        // Modbus TCP / OPC UA 网络参数
        public string Host { get; set; }
        public int Port { get; set; }
        public byte SlaveId { get; set; }
        public ushort RegisterStart { get; set; }
        public ushort RegisterCount { get; set; }

        // Modbus RTU 串口参数
        public string SerialPortName { get; set; }
        public int BaudRate { get; set; }

        // MQTT 订阅参数
        public string Topic { get; set; }
        public string MqttClientId { get; set; }

        // OPC UA 节点列表，格式 ns=2;s=Temperature,ns=2;s=Pressure
        public List<string> NodeIds { get; set; }

        // 点位单位映射，键为点位名
        public Dictionary<string, string> Units { get; set; }

        public DeviceConfig()
        {
            IntervalMs = 1000;
            Enabled = true;
            Port = 502;
            SlaveId = 1;
            RegisterStart = 0;
            RegisterCount = 4;
            BaudRate = 9600;
            NodeIds = new List<string>();
            Units = new Dictionary<string, string>();
        }
    }
}
