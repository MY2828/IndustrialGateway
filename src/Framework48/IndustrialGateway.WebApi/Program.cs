using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Owin.Hosting;

namespace IndustrialGateway.WebApi
{
    /// <summary>
    /// Windows 容器里的 API 主进程：OWIN 自宿主 + 前台阻塞。
    /// </summary>
    internal static class Program
    {
        private delegate bool ConsoleCtrlDelegate(uint ctrlType);

        [DllImport("kernel32.dll")]
        private static extern bool SetConsoleCtrlHandler(ConsoleCtrlDelegate handler, bool add);

        private static ManualResetEvent _stopEvent;

        private static void Main()
        {
            string url = Environment.GetEnvironmentVariable("API__URLS");
            if (string.IsNullOrWhiteSpace(url)) url = "http://+:8080/";
            if (!url.EndsWith("/", StringComparison.Ordinal)) url += "/";

            _stopEvent = new ManualResetEvent(false);
            SetConsoleCtrlHandler(OnConsoleCtrl, true);

            try
            {
                using (WebApp.Start<Startup>(url))
                {
                    Console.WriteLine("IndustrialGateway Web API (.NET Framework 4.8) listening on " + url);
                    Console.WriteLine("GET /health | /api/devices | /api/telemetry/latest | /api/telemetry/history");
                    _stopEvent.WaitOne(); // 前台阻塞，保持容器存活
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("[ERROR] " + ex.Message);
                Console.WriteLine("若是 URL 保留权限问题，请执行: netsh http add urlacl url=" + url + " user=Everyone");
            }
            finally
            {
                _stopEvent.Close();
            }
        }

        private static bool OnConsoleCtrl(uint ctrlType)
        {
            if (_stopEvent != null) _stopEvent.Set();
            return true;
        }
    }
}
