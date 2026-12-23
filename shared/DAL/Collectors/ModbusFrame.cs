using System;

namespace IndustrialGateway.DAL.Collectors
{
    /// <summary>
    /// Modbus 功能码 03（读保持寄存器）帧构建与解析。
    /// TCP = MBAP(7) + PDU；RTU = PDU + CRC16(2)。
    /// </summary>
    public static class ModbusFrame
    {
        private static int _transactionId;

        public static byte[] BuildTcpReadHoldingRegisters(byte slaveId, ushort start, ushort count)
        {
            ushort tx = (ushort)System.Threading.Interlocked.Increment(ref _transactionId);
            byte[] frame = new byte[12];
            frame[0] = (byte)(tx >> 8);
            frame[1] = (byte)(tx & 0xFF);
            frame[2] = 0x00;
            frame[3] = 0x00;
            frame[4] = 0x00;
            frame[5] = 0x06;                 // 后续 PDU 长度
            frame[6] = slaveId;
            frame[7] = 0x03;                 // FC03
            frame[8] = (byte)(start >> 8);
            frame[9] = (byte)(start & 0xFF);
            frame[10] = (byte)(count >> 8);
            frame[11] = (byte)(count & 0xFF);
            return frame;
        }

        public static byte[] BuildRtuReadHoldingRegisters(byte slaveId, ushort start, ushort count)
        {
            byte[] pdu = new byte[6];
            pdu[0] = slaveId;
            pdu[1] = 0x03;
            pdu[2] = (byte)(start >> 8);
            pdu[3] = (byte)(start & 0xFF);
            pdu[4] = (byte)(count >> 8);
            pdu[5] = (byte)(count & 0xFF);
            return AppendCrc16(pdu);
        }

        /// <summary>解析 TCP 响应，数据区从偏移 9 开始。</summary>
        public static ushort[] ParseTcpResponse(byte[] frame, ushort expectedCount)
        {
            if (frame == null || frame.Length < 9)
                throw new InvalidOperationException("Modbus TCP 响应帧过短");
            if (frame[7] == 0x83)
                throw new InvalidOperationException("Modbus 异常响应，异常码=" + frame[8]);
            int byteCount = frame[8];
            if (frame.Length < 9 + byteCount || byteCount != expectedCount * 2)
                throw new InvalidOperationException("Modbus TCP 响应长度不匹配");
            return ExtractRegisters(frame, 9, expectedCount);
        }

        /// <summary>校验 CRC 并解析 RTU 响应，数据区从偏移 3 开始。</summary>
        public static ushort[] ParseRtuResponse(byte[] frame, ushort expectedCount)
        {
            if (frame == null || frame.Length < 5 + expectedCount * 2)
                throw new InvalidOperationException("Modbus RTU 响应帧过短");
            if (!VerifyCrc16(frame))
                throw new InvalidOperationException("Modbus RTU CRC 校验失败");
            if (frame[1] == 0x83)
                throw new InvalidOperationException("Modbus 异常响应，异常码=" + frame[2]);
            int byteCount = frame[2];
            if (byteCount != expectedCount * 2 || frame.Length < 3 + byteCount + 2)
                throw new InvalidOperationException("Modbus RTU 响应长度不匹配");
            return ExtractRegisters(frame, 3, expectedCount);
        }

        private static ushort[] ExtractRegisters(byte[] frame, int offset, ushort count)
        {
            var values = new ushort[count];
            for (int i = 0; i < count; i++)
                values[i] = (ushort)((frame[offset + i * 2] << 8) | frame[offset + i * 2 + 1]);
            return values;
        }

        public static byte[] AppendCrc16(byte[] data)
        {
            ushort crc = CalcCrc16(data, 0, data.Length);
            byte[] result = new byte[data.Length + 2];
            Buffer.BlockCopy(data, 0, result, 0, data.Length);
            result[data.Length] = (byte)(crc & 0xFF);     // 低字节在前
            result[data.Length + 1] = (byte)(crc >> 8);
            return result;
        }

        public static bool VerifyCrc16(byte[] frame)
        {
            if (frame == null || frame.Length < 4) return false;
            int len = frame.Length - 2;
            ushort expected = (ushort)(frame[len] | (frame[len + 1] << 8));
            return CalcCrc16(frame, 0, len) == expected;
        }

        public static ushort CalcCrc16(byte[] data, int offset, int length)
        {
            ushort crc = 0xFFFF;
            for (int i = offset; i < offset + length; i++)
            {
                crc ^= data[i];
                for (int j = 0; j < 8; j++)
                {
                    if ((crc & 0x0001) != 0)
                        crc = (ushort)((crc >> 1) ^ 0xA001);
                    else
                        crc = (ushort)(crc >> 1);
                }
            }
            return crc;
        }
    }
}
