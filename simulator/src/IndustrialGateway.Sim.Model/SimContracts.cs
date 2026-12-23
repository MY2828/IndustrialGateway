using System;
using System.Collections.Generic;

namespace IndustrialGateway.Sim.Model
{
    /// <summary>模拟的容器运行模式：Linux 容器对应 .NET 8，Windows 容器对应 .NET Framework 4.8。</summary>
    public enum SimProfile
    {
        Linux,
        Windows
    }

    public enum ServiceState
    {
        Created,
        Starting,
        Running,
        Unhealthy,
        Stopped,
        Failed
    }

    /// <summary>等价于 compose.yml 里一个 service 的定义，只是把 image/entrypoint 换成本机可执行路径。</summary>
    public class SimServiceSpec
    {
        public string Name { get; set; }
        public string ImageLabel { get; set; }
        public string FileName { get; set; }
        public string Arguments { get; set; }
        public string WorkingDirectory { get; set; }
        public Dictionary<string, string> Environment { get; set; }
        public long MemoryLimitBytes { get; set; }
        public int HostPort { get; set; }
        public string HealthUrl { get; set; }
        public string[] DependsOn { get; set; }

        public SimServiceSpec()
        {
            Environment = new Dictionary<string, string>();
            DependsOn = new string[0];
        }
    }

    public class SimServiceState
    {
        public string Name { get; set; }
        public string ImageLabel { get; set; }
        public ServiceState State { get; set; }
        public int Pid { get; set; }
        public long MemoryPeakBytes { get; set; }
        public int HostPort { get; set; }
        public string Detail { get; set; }
    }

    public class SimLogEntry
    {
        public DateTime Time { get; set; }
        public string Service { get; set; }
        public string Level { get; set; }
        public string Text { get; set; }
    }
}
