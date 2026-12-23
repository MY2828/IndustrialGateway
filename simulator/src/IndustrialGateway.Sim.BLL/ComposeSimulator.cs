using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using IndustrialGateway.Sim.DAL;
using IndustrialGateway.Sim.Model;

namespace IndustrialGateway.Sim.BLL
{
    /// <summary>
    /// 本地编排器：把 compose.yml 的"多容器协同"翻译成本机多进程协同。
    /// 映射关系：
    ///   image / Dockerfile            → 已编译好的 .NET 程序集或 .exe
    ///   docker run -e                 → ProcessStartInfo.Environment
    ///   WORKDIR                       → ProcessStartInfo.WorkingDirectory
    ///   -v gateway-data:/app/data     → 本机 volumes/gateway-data 共享目录
    ///   --memory                      → Windows Job Object 内存上限
    ///   healthcheck                   → HTTP /health 轮询
    ///   depends_on                    → 按依赖顺序启动
    /// </summary>
    public sealed class ComposeSimulator : IDisposable
    {
        public event Action<SimLogEntry> LogReceived;
        public event Action StateChanged;

        private readonly string _gatewayRoot;
        private readonly string _volumeDir;
        private readonly List<SimServiceSpec> _specs;
        private readonly Dictionary<string, ManagedProcess> _processes = new Dictionary<string, ManagedProcess>();
        private readonly Dictionary<string, ServiceState> _states = new Dictionary<string, ServiceState>();
        private readonly object _sync = new object();
        private bool _disposed;

        public SimProfile Profile { get; private set; }
        public string VolumeDir { get { return _volumeDir; } }
        public IList<SimServiceSpec> Specs { get { return _specs; } }
        public bool IsRunning
        {
            get
            {
                lock (_sync)
                {
                    foreach (var kv in _processes)
                        if (kv.Value.IsRunning) return true;
                    return false;
                }
            }
        }

        public ComposeSimulator(SimProfile profile, string gatewayRoot)
        {
            Profile = profile;
            _gatewayRoot = Path.GetFullPath(gatewayRoot);
            _volumeDir = Path.Combine(_gatewayRoot, "simulator", "volumes", "gateway-data");
            Directory.CreateDirectory(_volumeDir);
            _specs = BuildSpecs(profile);
            foreach (var spec in _specs) _states[spec.Name] = ServiceState.Created;
        }

        /// <summary>从程序集所在目录向上搜索工程根目录（含 config/devices.json）。</summary>
        public static string FindGatewayRoot()
        {
            string dir = AppDomain.CurrentDomain.BaseDirectory;
            for (int i = 0; i < 10; i++)
            {
                if (File.Exists(Path.Combine(dir, "config", "devices.json")))
                    return dir;
                string parent = Directory.GetParent(dir) == null ? null : Directory.GetParent(dir).FullName;
                if (string.IsNullOrEmpty(parent) || parent == dir) break;
                dir = parent;
            }
            return @"D:\workbuddy\IndustrialGateway";
        }

        private List<SimServiceSpec> BuildSpecs(SimProfile profile)
        {
            string devicesFile = Path.Combine(_gatewayRoot, "config", "devices.json");
            var list = new List<SimServiceSpec>();

            if (profile == SimProfile.Linux)
            {
                string collectorDll = Path.Combine(_gatewayRoot, "src", "Net8", "IndustrialGateway.CollectorService",
                    "bin", "Release", "net8.0", "IndustrialGateway.CollectorService.dll");
                string apiDll = Path.Combine(_gatewayRoot, "src", "Net8", "IndustrialGateway.WebApi",
                    "bin", "Release", "net8.0", "IndustrialGateway.WebApi.dll");

                var collector = new SimServiceSpec
                {
                    Name = "collector",
                    ImageLabel = "ig-collector:net8 (模拟 Linux 容器)",
                    FileName = "dotnet",
                    Arguments = "\"" + collectorDll + "\"",
                    WorkingDirectory = Path.GetDirectoryName(collectorDll),
                    MemoryLimitBytes = 512L * 1024 * 1024
                };
                collector.Environment["GATEWAY__DATA_DIR"] = _volumeDir;
                collector.Environment["GATEWAY__DEVICES_FILE"] = devicesFile;
                collector.Environment["DOTNET_ROLL_FORWARD"] = "Major";
                collector.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

                var api = new SimServiceSpec
                {
                    Name = "api",
                    ImageLabel = "ig-api:net8 (模拟 Linux 容器)",
                    FileName = "dotnet",
                    Arguments = "\"" + apiDll + "\"",
                    WorkingDirectory = Path.GetDirectoryName(apiDll),
                    MemoryLimitBytes = 512L * 1024 * 1024,
                    HostPort = 8080,
                    HealthUrl = "http://127.0.0.1:8080/health",
                    DependsOn = new string[] { "collector" }
                };
                api.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:8080";
                api.Environment["GATEWAY__DATA_DIR"] = _volumeDir;
                api.Environment["GATEWAY__DEVICES_FILE"] = devicesFile;
                api.Environment["DOTNET_ROLL_FORWARD"] = "Major";
                api.Environment["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1";

                list.Add(collector);
                list.Add(api);
            }
            else
            {
                string collectorExe = Path.Combine(_gatewayRoot, "src", "Framework48", "IndustrialGateway.CollectorService",
                    "bin", "Release", "net48", "IndustrialGateway.CollectorService.exe");
                string apiExe = Path.Combine(_gatewayRoot, "src", "Framework48", "IndustrialGateway.WebApi",
                    "bin", "Release", "net48", "IndustrialGateway.WebApi.exe");

                var collector = new SimServiceSpec
                {
                    Name = "collector",
                    ImageLabel = "ig-collector:net48 (模拟 Windows 容器)",
                    FileName = collectorExe,
                    WorkingDirectory = Path.GetDirectoryName(collectorExe),
                    MemoryLimitBytes = 2048L * 1024 * 1024
                };
                collector.Environment["GATEWAY__DATA_DIR"] = _volumeDir;
                collector.Environment["GATEWAY__DEVICES_FILE"] = devicesFile;

                var api = new SimServiceSpec
                {
                    Name = "api",
                    ImageLabel = "ig-api:net48 (模拟 Windows 容器)",
                    FileName = apiExe,
                    WorkingDirectory = Path.GetDirectoryName(apiExe),
                    MemoryLimitBytes = 2048L * 1024 * 1024,
                    HostPort = 8080,
                    HealthUrl = "http://127.0.0.1:8080/health",
                    DependsOn = new string[] { "collector" }
                };
                api.Environment["API__URLS"] = "http://127.0.0.1:8080/";
                api.Environment["GATEWAY__DATA_DIR"] = _volumeDir;
                api.Environment["GATEWAY__DEVICES_FILE"] = devicesFile;

                list.Add(collector);
                list.Add(api);
            }

            return list;
        }

        public void StartAll()
        {
            Emit("SYS", "=== 模拟 docker compose -p industrial-gateway up -d --build ===");
            Emit("SYS", "运行模式: " + (Profile == SimProfile.Linux ? "Linux 容器等价 (.NET 8)" : "Windows 容器等价 (.NET Framework 4.8)"));
            Emit("SYS", "共享卷 gateway-data -> " + _volumeDir);
            Emit("SYS", "注: compose 中的 sqlserver/mqtt 未在本机模拟；采集服务按既定策略重试后降级内存仓储，链路仍可跑通。");

            StopAll();

            foreach (var spec in _specs)
            {
                if (!File.Exists(spec.FileName) && !IsOnPath(spec.FileName))
                {
                    SetState(spec.Name, ServiceState.Failed);
                    Emit("SYS", "[缺失] " + spec.Name + " 找不到可执行文件: " + spec.FileName + "（请先编译对应解决方案）");
                    continue;
                }

                SetState(spec.Name, ServiceState.Starting);
                var proc = new ManagedProcess(spec);
                proc.LogReceived += OnProcessLog;
                lock (_sync) _processes[spec.Name] = proc;
                try
                {
                    Emit("SYS", "[启动] " + spec.Name + " (" + spec.ImageLabel + ")");
                    proc.Start();
                    if (string.IsNullOrEmpty(spec.HealthUrl))
                    {
                        SetState(spec.Name, ServiceState.Running);
                    }
                    else
                    {
                        bool healthy = WaitHealthy(spec.HealthUrl, 15000);
                        SetState(spec.Name, healthy ? ServiceState.Running : ServiceState.Unhealthy);
                        Emit("SYS", healthy
                            ? "[健康] " + spec.Name + " " + spec.HealthUrl + " -> 200 OK"
                            : "[警告] " + spec.Name + " 健康检查未通过: " + spec.HealthUrl);
                    }
                }
                catch (Exception ex)
                {
                    SetState(spec.Name, ServiceState.Failed);
                    Emit("SYS", "[失败] " + spec.Name + " -> " + ex.Message);
                }
            }

            Emit("SYS", "=== 全部服务已拉起，可调用 GET http://127.0.0.1:8080/api/telemetry/latest ===");
            FireStateChanged();
        }

        private static bool IsOnPath(string fileName)
        {
            if (fileName.IndexOfAny(new char[] { '\\', '/' }) >= 0) return false;
            string path = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            foreach (string dir in path.Split(';'))
            {
                if (string.IsNullOrWhiteSpace(dir)) continue;
                try
                {
                    if (File.Exists(Path.Combine(dir, fileName + ".exe"))) return true;
                }
                catch (Exception) { }
            }
            return false;
        }

        private bool WaitHealthy(string url, int timeoutMs)
        {
            int waited = 0;
            while (waited < timeoutMs)
            {
                if (HealthProbe.Check(url, 0, 500)) return true;
                Thread.Sleep(400);
                waited += 400;
            }
            return false;
        }

        public void StopAll()
        {
            var names = new List<string>(_processes.Keys);
            names.Reverse();
            foreach (var name in names)
            {
                ManagedProcess proc;
                if (_processes.TryGetValue(name, out proc))
                {
                    proc.LogReceived -= OnProcessLog;
                    proc.Stop();
                    proc.Dispose();
                }
                SetState(name, ServiceState.Stopped);
            }
            lock (_sync) _processes.Clear();
            FireStateChanged();
        }

        public string GetLatestTelemetry()
        {
            return HealthProbe.HttpGet("http://127.0.0.1:8080/api/telemetry/latest", 3000);
        }

        public string GetHealth()
        {
            return HealthProbe.HttpGet("http://127.0.0.1:8080/health", 3000);
        }

        public IList<SimServiceState> GetStates()
        {
            var result = new List<SimServiceState>();
            lock (_sync)
            {
                foreach (var spec in _specs)
                {
                    ManagedProcess proc;
                    _processes.TryGetValue(spec.Name, out proc);
                    result.Add(new SimServiceState
                    {
                        Name = spec.Name,
                        ImageLabel = spec.ImageLabel,
                        State = _states[spec.Name],
                        Pid = proc != null ? proc.Pid : 0,
                        MemoryPeakBytes = proc != null ? proc.PeakMemoryBytes : 0L,
                        HostPort = spec.HostPort,
                        Detail = proc != null && proc.JobError != null ? "JobObject: " + proc.JobError : ""
                    });
                }
            }
            return result;
        }

        private void SetState(string name, ServiceState state)
        {
            lock (_sync) _states[name] = state;
            FireStateChanged();
        }

        private void FireStateChanged()
        {
            var handler = StateChanged;
            if (handler != null) handler();
        }

        private void OnProcessLog(SimLogEntry entry)
        {
            Emit(entry.Level, entry.Text, entry.Service);
        }

        private void Emit(string level, string text, string service = "compose")
        {
            var handler = LogReceived;
            if (handler != null)
            {
                handler(new SimLogEntry
                {
                    Time = DateTime.Now,
                    Service = service,
                    Level = level,
                    Text = text
                });
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            StopAll();
        }
    }
}
