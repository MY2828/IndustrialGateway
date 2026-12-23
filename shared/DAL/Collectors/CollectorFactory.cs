using System;
using IndustrialGateway.Model.Contracts;
using IndustrialGateway.Model.Entities;

namespace IndustrialGateway.DAL.Collectors
{
    /// <summary>
    /// 简单工厂：按协议类型创建对应采集器（对应三层架构中 DAL 的职责）。
    /// </summary>
    public static class CollectorFactory
    {
        public static IDataSourceCollector Create(ProtocolType protocol)
        {
            switch (protocol)
            {
                case ProtocolType.Simulated: return new SimulatedCollector();
                case ProtocolType.ModbusTcp: return new ModbusTcpCollector();
                case ProtocolType.ModbusRtu: return new ModbusRtuCollector();
                case ProtocolType.Mqtt: return new MqttCollector();
                case ProtocolType.OpcUa: return new OpcUaCollector();
                default: throw new NotSupportedException("未支持的协议：" + protocol);
            }
        }
    }
}
