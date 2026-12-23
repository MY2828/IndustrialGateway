namespace IndustrialGateway.Model.Entities
{
    /// <summary>
    /// 数据源协议类型。对应 DAL 层的一个 IDataSourceCollector 实现。
    /// </summary>
    public enum ProtocolType
    {
        Simulated = 0,
        ModbusTcp = 1,
        Mqtt = 2,
        OpcUa = 3,
        ModbusRtu = 4
    }
}
