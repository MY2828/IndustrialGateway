using System;
using System.Collections.Generic;
using IndustrialGateway.Model.Entities;

namespace IndustrialGateway.Model.Contracts
{
    /// <summary>
    /// 遥测数据仓储接口，由 DAL 层的 SQL Server / 内存实现提供。
    /// </summary>
    public interface ITelemetryRepository
    {
        string ModeName { get; }

        void EnsureSchema();

        void SaveBatch(IList<TelemetryRecord> records);

        IList<TelemetryRecord> Query(string deviceId, DateTime fromUtc, DateTime toUtc, int top);
    }
}
