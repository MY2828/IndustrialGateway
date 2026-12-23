using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using IndustrialGateway.Sim.Model;

namespace IndustrialGateway.Sim.DAL
{
    /// <summary>
    /// 把一个普通 Windows 进程当作"容器主进程"来管理：
    /// - 环境变量注入（等价于 docker run -e）
    /// - 工作目录（等价于 WORKDIR）
    /// - Job Object 内存上限（等价于 --memory / Cgroups）
    /// - stdout/stderr 逐行采集（等价于 docker logs -f）
    /// </summary>
    public sealed class ManagedProcess : IDisposable
    {
        public event Action<SimLogEntry> LogReceived;

        private readonly SimServiceSpec _spec;
        private readonly JobObject _job;
        private Process _process;
        private bool _disposed;

        public int Pid { get { return _process != null && !_process.HasExited ? _process.Id : 0; } }
        public bool IsRunning { get { return _process != null && !_process.HasExited; } }
        public int ExitCode { get { return _process != null && _process.HasExited ? _process.ExitCode : 0; } }
        public long PeakMemoryBytes { get { return _job != null ? _job.GetPeakMemoryBytes() : 0L; } }
        public string JobError { get { return _job != null ? _job.LastError : null; } }
        public string SpecJson { get { return _spec.ImageLabel; } }

        public ManagedProcess(SimServiceSpec spec)
        {
            _spec = spec;
            _job = new JobObject(spec.MemoryLimitBytes);
        }

        public void Start()
        {
            var psi = new ProcessStartInfo();
            psi.FileName = _spec.FileName;
            psi.Arguments = _spec.Arguments ?? string.Empty;
            psi.WorkingDirectory = _spec.WorkingDirectory;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            // 子进程未强制 UTF-8 时按系统 ANSI 代码页输出（中文 Windows 为 GBK/936），
            // 用 Encoding.Default 解码才能正确显示采集服务与 OWIN 的中文日志。
            psi.StandardOutputEncoding = Encoding.Default;
            psi.StandardErrorEncoding = Encoding.Default;

            foreach (KeyValuePair<string, string> kv in _spec.Environment)
            {
                psi.Environment[kv.Key] = kv.Value;
            }

            _process = new Process();
            _process.StartInfo = psi;
            _process.EnableRaisingEvents = true;
            _process.OutputDataReceived += OnOutput;
            _process.ErrorDataReceived += OnError;

            if (!_process.Start())
                throw new InvalidOperationException("无法启动进程: " + psi.FileName);

            if (!_job.Attach(_process))
                Emit("WARN", "Job Object 附加失败（不影响运行）: " + _job.LastError);

            _process.BeginOutputReadLine();
            _process.BeginErrorReadLine();

            Emit("INFO", "容器主进程已启动 PID=" + _process.Id +
                "  内存上限=" + (_spec.MemoryLimitBytes / 1024 / 1024) + "MB" +
                (_spec.HostPort > 0 ? "  端口=" + _spec.HostPort : string.Empty));
        }

        private void OnOutput(object sender, DataReceivedEventArgs e)
        {
            if (!string.IsNullOrEmpty(e.Data)) Emit("OUT", e.Data);
        }

        private void OnError(object sender, DataReceivedEventArgs e)
        {
            if (!string.IsNullOrEmpty(e.Data)) Emit("ERR", e.Data);
        }

        private void Emit(string level, string text)
        {
            var handler = LogReceived;
            if (handler != null)
            {
                handler(new SimLogEntry
                {
                    Time = DateTime.Now,
                    Service = _spec.Name,
                    Level = level,
                    Text = text
                });
            }
        }

        /// <summary>停止主进程。注意：真实 docker stop 会先发 SIGTERM，本机模拟直接终止子进程。</summary>
        public void Stop()
        {
            if (_process == null) return;
            try
            {
                if (!_process.HasExited)
                {
                    _process.Kill();
                    _process.WaitForExit(3000);
                }
            }
            catch (InvalidOperationException)
            {
                // 进程已退出
            }
            catch (Exception ex)
            {
                Emit("WARN", "停止进程时出错: " + ex.Message);
            }
            Emit("INFO", "已停止（真实容器对应 SIGTERM → 主进程退出 → 容器销毁）");
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            Stop();
            if (_process != null)
            {
                _process.OutputDataReceived -= OnOutput;
                _process.ErrorDataReceived -= OnError;
                _process.Dispose();
                _process = null;
            }
            if (_job != null) _job.Dispose();
        }
    }
}
