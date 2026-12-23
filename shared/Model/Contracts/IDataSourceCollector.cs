using System;
using System.Collections.Generic;
using IndustrialGateway.Model.Entities;

namespace IndustrialGateway.Model.Contracts
{
    /// <summary>
    /// 所有协议采集器的统一抽象。
    /// 轮询型协议（Modbus/OPC UA/模拟）在 Read 时即时取值；
    /// 订阅型协议（MQTT）在后台接收消息并缓存最新值，Read 时返回快照。
    /// </summary>
    public interface IDataSourceCollector : IDisposable
    {
        ProtocolType Protocol { get; }

        /// <summary>连接或初始化数据源，失败时抛异常由 BLL 记录状态。</summary>
        void Open(DeviceConfig device);

        /// <summary>返回当前这一轮采集到的点位。</summary>
        IList<TelemetryPoint> Read(DeviceConfig device);

        /// <summary>关闭连接，释放底层资源。</summary>
        void Close();
    }
}
