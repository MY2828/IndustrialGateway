using System;
using System.Net;
using System.Net.Sockets;

namespace IndustrialGateway.Sim.DAL
{
    /// <summary>等价于 compose.yml 里的 healthcheck：轮询 HTTP /health 或 TCP 端口。</summary>
    public static class HealthProbe
    {
        public static bool Check(string healthUrl, int hostPort, int timeoutMs)
        {
            if (!string.IsNullOrWhiteSpace(healthUrl))
            {
                try
                {
                    var req = (HttpWebRequest)WebRequest.Create(healthUrl);
                    req.Timeout = timeoutMs;
                    req.ReadWriteTimeout = timeoutMs;
                    req.Method = "GET";
                    using (var resp = (HttpWebResponse)req.GetResponse())
                    {
                        return resp.StatusCode == HttpStatusCode.OK;
                    }
                }
                catch (WebException)
                {
                    return false;
                }
                catch (Exception)
                {
                    return false;
                }
            }

            if (hostPort <= 0) return true;

            try
            {
                using (var client = new TcpClient())
                {
                    var result = client.BeginConnect("127.0.0.1", hostPort, null, null);
                    bool ok = result.AsyncWaitHandle.WaitOne(timeoutMs, false);
                    if (!ok) return false;
                    client.EndConnect(result);
                    return true;
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static string HttpGet(string url, int timeoutMs)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Timeout = timeoutMs;
            req.Method = "GET";
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var reader = new System.IO.StreamReader(resp.GetResponseStream(), System.Text.Encoding.UTF8))
            {
                return reader.ReadToEnd();
            }
        }
    }
}
