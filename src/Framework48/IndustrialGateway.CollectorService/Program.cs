using System;
using System.Runtime.InteropServices;
using System.Threading;
using IndustrialGateway.BLL.Services;

namespace IndustrialGateway.CollectorService
{
    /// <summary>
    /// .NET Framework 4.8 采集服务宿主，运行在 Windows 容器中。
    /// 进程必须前台阻塞：容器主进程退出即容器停止。
    /// </summary>
    internal static class Program
    {
        private delegate bool ConsoleCtrlDelegate(uint ctrlType);

        [DllImport("kernel32.dll")]
        private static extern bool SetConsoleCtrlHandler(ConsoleCtrlDelegate handler, bool add);

        private static ManualResetEvent _stopEvent;

        private static void Main()
        {
            Console.WriteLine("IndustrialGateway Collector (.NET Framework 4.8 / Windows Container)");
            _stopEvent = new ManualResetEvent(false);
            SetConsoleCtrlHandler(OnConsoleCtrl, true);

            string mode, message;
            var service = GatewayRuntime.Create(out mode, out message);
            Console.WriteLine("[DB] " + message);
            service.Start();
            Console.WriteLine("[RUN] 采集已启动，等待退出信号（docker stop / Ctrl+C）...");

            var reporter = new Timer(_ =>
            {
                var status = service.GetStatus();
                Console.WriteLine("[" + DateTime.Now.ToString("HH:mm:ss") + "]" +
                    " 点位=" + status.TotalPointsCollected +
                    " 错误=" + status.ErrorCount +
                    " 仓储=" + status.DatabaseMode);
            }, null, 1000, 5000);

            _stopEvent.WaitOne(); // 前台阻塞，保持容器存活

            reporter.Dispose();
            service.Stop();
            service.Dispose();
            _stopEvent.Close();
            Console.WriteLine("[STOP] 采集服务已停止");
        }

        private static bool OnConsoleCtrl(uint ctrlType)
        {
            // 0=Ctrl+C, 1=Ctrl+Break, 2=控制台关闭, 5=注销, 6=系统关机
            if (_stopEvent != null) _stopEvent.Set();
            return true;
        }
    }
}
