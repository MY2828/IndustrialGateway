using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using IndustrialGateway.Model.Contracts;
using IndustrialGateway.Model.Entities;

namespace IndustrialGateway.DAL.Repositories
{
    /// <summary>
    /// 内存降级仓储：数据库还没就绪时保证采集链路和 API 仍然可运行。
    /// </summary>
    public class InMemoryTelemetryRepository : ITelemetryRepository
    {
        private const int MaxRecords = 10000;
        private readonly ConcurrentQueue<TelemetryRecord> _records = new ConcurrentQueue<TelemetryRecord>();
        private long _nextId;

        public string ModeName { get { return "InMemory (degraded)"; } }

        public void EnsureSchema()
        {
            // 内存模式无需建表
        }

        public void SaveBatch(IList<TelemetryRecord> records)
        {
            if (records == null) return;
            foreach (var r in records)
            {
                r.Id = System.Threading.Interlocked.Increment(ref _nextId);
                _records.Enqueue(r);
            }
            TelemetryRecord dropped;
            while (_records.Count > MaxRecords && _records.TryDequeue(out dropped))
            {
            }
        }

        public IList<TelemetryRecord> Query(string deviceId, DateTime fromUtc, DateTime toUtc, int top)
        {
            if (top <= 0) top = 100;
            return _records
                .Where(r => (string.IsNullOrEmpty(deviceId) || r.DeviceId == deviceId)
                         && r.TimestampUtc >= fromUtc && r.TimestampUtc <= toUtc)
                .OrderByDescending(r => r.TimestampUtc)
                .Take(top)
                .ToList();
        }
    }
}
