using System;
using System.Runtime.InteropServices;
using System.Threading;
using IndustrialGateway.BLL.Services;

namespace IndustrialGateway.CollectorService
{
    /// <summary>
    /// .NET 8 采集服务宿主，运行在 Linux 容器中。
    /// SIGTERM（docker stop）时优雅停机并释放串口 / TCP / MQTT / OPC UA 连接。
    /// </summary>
    internal static class Program
    {
        private static void Main()
        {
            Console.WriteLine("IndustrialGateway Collector (.NET 8 / Linux Container)");
            using (var stop = new ManualResetEventSlim(false))
            using (var sigTerm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, ctx =>
            {
                ctx.Cancel = true;
                stop.Set();
            }))
            using (var sigInt = PosixSignalRegistration.Create(PosixSignal.SIGINT, ctx =>
            {
                ctx.Cancel = true;
                stop.Set();
            }))
            {
                string mode, message;
                var service = GatewayRuntime.Create(out mode, out message);
                Console.WriteLine("[DB] " + message);
                service.Start();
                Console.WriteLine("[RUN] 采集已启动，等待 SIGTERM / Ctrl+C ...");

                using (var reporter = new Timer(_ =>
                {
                    var status = service.GetStatus();
                    Console.WriteLine("[" + DateTime.Now.ToString("HH:mm:ss") + "]" +
                        " 点位=" + status.TotalPointsCollected +
                        " 错误=" + status.ErrorCount +
                        " 仓储=" + status.DatabaseMode);
                }, null, 1000, 5000))
                {
                    stop.Wait(); // 前台阻塞，保持容器存活
                }

                service.Stop();
                service.Dispose();
                Console.WriteLine("[STOP] 采集服务已停止");
            }
        }
    }
}
