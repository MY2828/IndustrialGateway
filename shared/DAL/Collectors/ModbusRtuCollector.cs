using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Ports;
using System.Runtime.InteropServices;
using IndustrialGateway.Model.Contracts;
using IndustrialGateway.Model.Entities;

namespace IndustrialGateway.DAL.Collectors
{
    /// <summary>
    /// Modbus RTU 串口采集器：功能码 03 + CRC16 校验。
    /// 注意：串口设备通常不能与多个进程同时打开，容器需做串口设备透传。
    /// </summary>
    public class ModbusRtuCollector : IDataSourceCollector
    {
        private SerialPort _port;

        public ProtocolType Protocol { get { return ProtocolType.ModbusRtu; } }

        public void Open(DeviceConfig device)
        {
            Close();
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                throw new PlatformNotSupportedException("System.IO.Ports 仅支持 Windows；Linux 下请改用 USB 转串口设备映射或 Modbus TCP 网关");

            string portName = string.IsNullOrWhiteSpace(device.SerialPortName) ? "COM3" : device.SerialPortName;
            _port = new SerialPort(portName, device.BaudRate > 0 ? device.BaudRate : 9600, Parity.None, 8, StopBits.One);
            _port.ReadTimeout = 2000;
            _port.WriteTimeout = 2000;
            _port.Open();
        }

        public IList<TelemetryPoint> Read(DeviceConfig device)
        {
            if (_port == null || !_port.IsOpen) Open(device);
            ushort count = device.RegisterCount > 0 ? device.RegisterCount : (ushort)1;

            byte[] request = ModbusFrame.BuildRtuReadHoldingRegisters(device.SlaveId, device.RegisterStart, count);
            _port.DiscardInBuffer();
            _port.Write(request, 0, request.Length);

            // RTU 响应 = 从站(1) + 功能码(1) + 字节数(1) + 数据(2*count) + CRC(2)
            int expectedLength = 5 + count * 2;
            byte[] response = new byte[expectedLength];
            int offset = 0;
            while (offset < expectedLength)
            {
                int b = _port.ReadByte();
                if (b < 0) throw new IOException("串口读取超时");
                response[offset++] = (byte)b;
            }

            ushort[] registers = ModbusFrame.ParseRtuResponse(response, count);
            return ModbusTcpCollector.ToPoints(device, registers);
        }

        public void Close()
        {
            if (_port != null)
            {
                try { if (_port.IsOpen) _port.Close(); } catch (IOException) { }
                _port.Dispose();
                _port = null;
            }
        }

        public void Dispose() { Close(); }
    }
}
