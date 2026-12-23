using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using IndustrialGateway.DAL.Collectors;
using IndustrialGateway.Model.Contracts;
using IndustrialGateway.Model.Entities;
using Newtonsoft.Json;

namespace IndustrialGateway.BLL.Services
{
    /// <summary>
    /// 采集调度服务（BLL 核心）：
    /// 每台启用的设备一个后台工作线程 → 调用 DAL 采集器 → 归一化点位 → 批量写仓储 → 输出最新值快照。
    /// </summary>
    public class CollectorHostService : IDisposable
    {
        private readonly ITelemetryRepository _repository;
        private readonly DeviceConfigProvider _configProvider;
        private readonly string _dataDir;
        private CancellationTokenSource _cts;
        private readonly List<Thread> _workers = new List<Thread>();
        private readonly Dictionary<string, DeviceRuntimeStatus> _statusMap =
            new Dictionary<string, DeviceRuntimeStatus>();
        private readonly object _statusLock = new object();
        private readonly Dictionary<string, List<TelemetryPoint>> _latest =
            new Dictionary<string, List<TelemetryPoint>>();
        private readonly object _latestLock = new object();

        private string _gatewayId;
        private DateTime _startedAtUtc;
        private bool _running;
        private int _totalPoints;
        private int _errorCount;

        public ITelemetryRepository Repository { get { return _repository; } }
        public bool Running { get { return _running; } }

        public CollectorHostService(ITelemetryRepository repository, DeviceConfigProvider configProvider, string dataDir)
        {
            _repository = repository ?? throw new ArgumentNullException("repository");
            _configProvider = configProvider ?? new DeviceConfigProvider();
            _dataDir = string.IsNullOrWhiteSpace(dataDir) ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data") : dataDir;
            Directory.CreateDirectory(_dataDir);
        }

        public void Start()
        {
            if (_running) return;
            var config = _configProvider.Load();
            _gatewayId = config.GatewayId;
            _startedAtUtc = DateTime.UtcNow;
            _cts = new CancellationTokenSource();
            _running = true;

            lock (_statusLock) _statusMap.Clear();

            foreach (var device in config.Devices)
            {
                var runtime = new DeviceRuntimeStatus
                {
                    DeviceId = device.Id,
                    DeviceName = device.Name,
                    Protocol = device.Protocol.ToString(),
                    Enabled = device.Enabled
                };
                lock (_statusLock) _statusMap[device.Id] = runtime;

                if (!device.Enabled) continue;

                var captured = device;
                var thread = new Thread(() => WorkerLoop(captured, runtime))
                {
                    IsBackground = true,
                    Name = "Collector-" + device.Id
                };
                _workers.Add(thread);
                thread.Start();
            }
        }

        private void WorkerLoop(DeviceConfig device, DeviceRuntimeStatus runtime)
        {
            IDataSourceCollector collector = null;
            CancellationToken token = _cts.Token;

            while (!token.IsCancellationRequested)
            {
                try
                {
                    if (collector == null)
                    {
                        collector = CollectorFactory.Create(device.Protocol);
                        collector.Open(device);
                    }

                    IList<TelemetryPoint> points = collector.Read(device);
                    if (points != null && points.Count > 0)
                    {
                        var records = new List<TelemetryRecord>(points.Count);
                        foreach (var p in points)
                        {
                            records.Add(new TelemetryRecord
                            {
                                DeviceId = p.DeviceId,
                                DeviceName = p.DeviceName,
                                PointName = p.PointName,
                                Value = p.Value,
                                Unit = p.Unit,
                                Quality = p.Quality,
                                TimestampUtc = p.TimestampUtc
                            });
                        }
                        _repository.SaveBatch(records);
                        Interlocked.Add(ref _totalPoints, records.Count);

                        lock (_latestLock) _latest[device.Id] = new List<TelemetryPoint>(points);
                        WriteLatestSnapshot();

                        lock (_statusLock)
                        {
                            runtime.LastSuccessUtc = DateTime.UtcNow;
                            runtime.SuccessCount++;
                            runtime.LastError = null;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref _errorCount);
                    lock (_statusLock) runtime.LastError = ex.Message;
                    if (collector != null)
                    {
                        try { collector.Close(); } catch (Exception) { }
                        collector = null; // 下一轮重连
                    }
                }

                int interval = device.IntervalMs > 100 ? device.IntervalMs : 1000;
                token.WaitHandle.WaitOne(interval);
            }

            if (collector != null)
            {
                try { collector.Dispose(); } catch (Exception) { }
            }
        }

        private void WriteLatestSnapshot()
        {
            try
            {
                List<TelemetryPoint> all;
                lock (_latestLock)
                {
                    all = new List<TelemetryPoint>();
                    foreach (var kv in _latest) all.AddRange(kv.Value);
                }
                string json = JsonConvert.SerializeObject(all, Formatting.None);
                string path = Path.Combine(_dataDir, "latest.json");
                string temp = path + ".tmp";
                File.WriteAllText(temp, json);
                File.Copy(temp, path, true);
                File.Delete(temp);
            }
            catch (IOException) { }
        }

        public GatewayStatus GetStatus()
        {
            var status = new GatewayStatus
            {
                GatewayId = _gatewayId,
                StartedAtUtc = _startedAtUtc,
                Running = _running,
                DatabaseMode = _repository.ModeName,
                TotalPointsCollected = _totalPoints,
                ErrorCount = _errorCount
            };
            lock (_statusLock)
            {
                foreach (var kv in _statusMap)
                {
                    status.Devices.Add(new DeviceRuntimeStatus
                    {
                        DeviceId = kv.Value.DeviceId,
                        DeviceName = kv.Value.DeviceName,
                        Protocol = kv.Value.Protocol,
                        Enabled = kv.Value.Enabled,
                        LastSuccessUtc = kv.Value.LastSuccessUtc,
                        LastError = kv.Value.LastError,
                        SuccessCount = kv.Value.SuccessCount
                    });
                }
            }
            return status;
        }

        public IList<TelemetryPoint> GetLatest()
        {
            var result = new List<TelemetryPoint>();
            string path = Path.Combine(_dataDir, "latest.json");
            if (File.Exists(path))
            {
                try
                {
                    return JsonConvert.DeserializeObject<List<TelemetryPoint>>(File.ReadAllText(path))
                        ?? result;
                }
                catch (Exception) { }
            }
            lock (_latestLock)
            {
                foreach (var kv in _latest) result.AddRange(kv.Value);
            }
            return result;
        }

        public IList<TelemetryRecord> QueryHistory(string deviceId, DateTime fromUtc, DateTime toUtc, int top)
        {
            return _repository.Query(deviceId, fromUtc, toUtc, top);
        }

        public void Stop()
        {
            if (!_running) return;
            _running = false;
            if (_cts != null) _cts.Cancel();
            foreach (var t in _workers)
            {
                try { if (t.IsAlive) t.Join(2000); } catch (Exception) { }
            }
            _workers.Clear();
        }

        public void Dispose()
        {
            Stop();
            if (_cts != null) { _cts.Dispose(); _cts = null; }
        }
    }
}
