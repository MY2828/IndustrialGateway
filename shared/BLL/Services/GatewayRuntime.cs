using System;
using System.Threading;
using IndustrialGateway.DAL.Repositories;
using IndustrialGateway.Model.Contracts;

namespace IndustrialGateway.BLL.Services
{
    /// <summary>
    /// 组合根：装配仓储与服务。数据库连不上时自动降级到内存仓储，
    /// 保证容器刚启动、SQL Server 尚未就绪时采集链路依然存活。
    /// </summary>
    public static class GatewayRuntime
    {
        public static CollectorHostService Create(out string repositoryMode, out string message)
        {
            repositoryMode = "";
            message = "";
            string connectionString = Environment.GetEnvironmentVariable("SQL__CONNECTIONSTRING");
            string dataDir = Environment.GetEnvironmentVariable("GATEWAY__DATA_DIR");
            if (string.IsNullOrWhiteSpace(dataDir)) dataDir = "data";

            ITelemetryRepository repository;
            if (!string.IsNullOrWhiteSpace(connectionString))
            {
                // 容器启动时 SQL Server 可能仍在初始化，做有限次重试后再降级
                var sql = new SqlTelemetryRepository(connectionString);
                string lastError = "";
                repository = null;
                for (int attempt = 1; attempt <= 5; attempt++)
                {
                    try
                    {
                        sql.EnsureSchema();
                        repository = sql;
                        repositoryMode = sql.ModeName;
                        message = "已连接 SQL Server（第 " + attempt + " 次尝试）";
                        break;
                    }
                    catch (Exception ex)
                    {
                        lastError = ex.Message;
                        if (attempt < 5) Thread.Sleep(2000);
                    }
                }
                if (repository == null)
                {
                    repository = new InMemoryTelemetryRepository();
                    repositoryMode = repository.ModeName;
                    message = "SQL Server 暂不可用，已降级内存模式：" + lastError;
                }
            }
            else
            {
                repository = new InMemoryTelemetryRepository();
                repositoryMode = repository.ModeName;
                message = "未配置 SQL__CONNECTIONSTRING，使用内存仓储";
            }

            return new CollectorHostService(repository, new DeviceConfigProvider(), dataDir);
        }
    }
}
