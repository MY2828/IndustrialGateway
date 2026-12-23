using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;
using IndustrialGateway.Model.Contracts;
using IndustrialGateway.Model.Entities;
using GatewayProtocol = IndustrialGateway.Model.Entities.ProtocolType;

namespace IndustrialGateway.DAL.Collectors
{
    /// <summary>
    /// Modbus TCP 采集器：功能码 03 读取保持寄存器。
    /// </summary>
    public class ModbusTcpCollector : IDataSourceCollector
    {
        private TcpClient _client;
        private NetworkStream _stream;

        public GatewayProtocol Protocol { get { return GatewayProtocol.ModbusTcp; } }

        public void Open(DeviceConfig device)
        {
            Close();
            _client = new TcpClient();
            _client.ReceiveTimeout = 3000;
            _client.SendTimeout = 3000;
            _client.Connect(device.Host, device.Port > 0 ? device.Port : 502);
            _stream = _client.GetStream();
        }

        public IList<TelemetryPoint> Read(DeviceConfig device)
        {
            if (_stream == null) Open(device);
            ushort count = device.RegisterCount > 0 ? device.RegisterCount : (ushort)1;

            byte[] request = ModbusFrame.BuildTcpReadHoldingRegisters(device.SlaveId, device.RegisterStart, count);
            _stream.Write(request, 0, request.Length);

            // 先读 7 字节 MBAP 头，再从长度字段得知剩余字节数
            byte[] header = ReadExact(_stream, 7);
            int pduLength = (header[4] << 8) | header[5];
            byte[] response = new byte[7 + pduLength];
            Buffer.BlockCopy(header, 0, response, 0, 7);
            byte[] body = ReadExact(_stream, pduLength);
            Buffer.BlockCopy(body, 0, response, 7, pduLength);

            ushort[] registers = ModbusFrame.ParseTcpResponse(response, count);
            return ToPoints(device, registers);
        }

        private static byte[] ReadExact(Stream stream, int count)
        {
            byte[] buffer = new byte[count];
            int offset = 0;
            while (offset < count)
            {
                int read = stream.Read(buffer, offset, count - offset);
                if (read <= 0) throw new IOException("Modbus TCP 连接已关闭");
                offset += read;
            }
            return buffer;
        }

        internal static IList<TelemetryPoint> ToPoints(DeviceConfig device, ushort[] registers)
        {
            var points = new List<TelemetryPoint>();
            DateTime now = DateTime.UtcNow;
            for (int i = 0; i < registers.Length; i++)
            {
                string pointName = "HR" + (device.RegisterStart + i);
                string unit;
                if (device.Units == null || !device.Units.TryGetValue(pointName, out unit)) unit = "";
                points.Add(new TelemetryPoint
                {
                    DeviceId = device.Id,
                    DeviceName = device.Name,
                    PointName = pointName,
                    Value = registers[i],
                    Unit = unit,
                    Quality = "Good",
                    TimestampUtc = now
                });
            }
            return points;
        }

        public void Close()
        {
            if (_stream != null) { _stream.Dispose(); _stream = null; }
            if (_client != null) { _client.Dispose(); _client = null; }
        }

        public void Dispose() { Close(); }
    }
}
