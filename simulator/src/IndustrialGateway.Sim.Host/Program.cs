using System;
using System.Text;
using System.Threading;
using IndustrialGateway.Sim.BLL;
using IndustrialGateway.Sim.Model;

namespace IndustrialGateway.Sim.Host
{
    /// <summary>
    /// 命令行版模拟执行宿主：等价于 docker compose up + docker compose logs -f + docker stats。
    /// 用法：IndustrialGateway.Sim.Host.exe [--profile linux|windows] [--build-only] [--once]
    /// </summary>
    internal static class Program
    {
        private static readonly object OutputLock = new object();

        private static int Main(string[] args)
        {
            try
            {
                Console.OutputEncoding = Encoding.UTF8;
            }
            catch (Exception) { }

            SimProfile profile = SimProfile.Linux;
            bool buildOnly = false;
            bool once = false;

            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--profile" && i + 1 < args.Length)
                {
                    profile = args[i + 1].Equals("windows", StringComparison.OrdinalIgnoreCase)
                        ? SimProfile.Windows : SimProfile.Linux;
                    i++;
                }
                else if (args[i] == "--build-only") buildOnly = true;
                else if (args[i] == "--once") once = true;
            }

            string root = ComposeSimulator.FindGatewayRoot();
            Console.WriteLine("工程根目录: " + root);

            foreach (string line in DockerfileSimulator.Describe(profile, root))
                Console.WriteLine(line);

            if (buildOnly) return 0;

            using (var sim = new ComposeSimulator(profile, root))
            {
                sim.LogReceived += OnLog;
                Console.CancelKeyPress += (s, e) =>
                {
                    e.Cancel = true;
                    sim.StopAll();
                };

                sim.StartAll();
                PrintStats(sim);

                if (!once)
                {
                    Thread.Sleep(2500);
                    TryPrintApi(sim);

                    Console.WriteLine();
                    Console.WriteLine("按 Ctrl+C 停止（等价于 docker compose down）...");
                    while (sim.IsRunning)
                    {
                        Thread.Sleep(5000);
                        PrintStats(sim);
                    }
                }
                else
                {
                    Thread.Sleep(2500);
                    TryPrintApi(sim);
                    sim.StopAll();
                }
            }
            return 0;
        }

        private static void TryPrintApi(ComposeSimulator sim)
        {
            try
            {
                Console.WriteLine();
                Console.WriteLine("GET /health  -> " + sim.GetHealth());
                Console.WriteLine("GET /api/telemetry/latest -> " + sim.GetLatestTelemetry());
            }
            catch (Exception ex)
            {
                Console.WriteLine("[API] 调用失败: " + ex.Message);
            }
        }

        private static void PrintStats(ComposeSimulator sim)
        {
            Console.WriteLine();
            Console.WriteLine("NAME        STATE       PID     MEM-PEAK(MB)   PORTS");
            foreach (var st in sim.GetStates())
            {
                Console.WriteLine(string.Format("{0,-12}{1,-12}{2,-8}{3,-15}{4}",
                    st.Name, st.State, st.Pid,
                    (st.MemoryPeakBytes / 1024.0 / 1024.0).ToString("F1"),
                    st.HostPort > 0 ? "127.0.0.1:" + st.HostPort : "-"));
            }
        }

        private static void OnLog(SimLogEntry entry)
        {
            lock (OutputLock)
            {
                ConsoleColor old = Console.ForegroundColor;
                Console.ForegroundColor = entry.Level == "ERR" ? ConsoleColor.Red
                    : entry.Level == "WARN" ? ConsoleColor.Yellow
                    : entry.Service == "compose" ? ConsoleColor.Cyan : ConsoleColor.Gray;
                Console.WriteLine("[" + entry.Time.ToString("HH:mm:ss") + "] [" + entry.Service + "/" + entry.Level + "] " + entry.Text);
                Console.ForegroundColor = old;
            }
        }
    }
}
