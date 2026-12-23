using System;
using System.Collections.Generic;
using System.IO;
using IndustrialGateway.Sim.Model;

namespace IndustrialGateway.Sim.BLL
{
    /// <summary>
    /// 把 Dockerfile 的多阶段构建"翻译"成本机 dotnet publish，逐层打印映射关系。
    /// 让你在没有 Docker 的机器上也能看清镜像分层到底在做什么。
    /// </summary>
    public static class DockerfileSimulator
    {
        public static IList<string> Describe(SimProfile profile, string gatewayRoot)
        {
            var lines = new List<string>();
            if (profile == SimProfile.Linux)
            {
                lines.Add("=== 模拟 docker build -f docker/linux/Dockerfile.collector . ===");
                lines.Add("Layer 1/5  FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build");
                lines.Add("           → 本机等价: 使用已安装的 .NET SDK (" + GetSdkVersion() + ")");
                lines.Add("Layer 2/5  WORKDIR /src ; COPY *.csproj . ; RUN dotnet restore");
                lines.Add("           → 本机等价: 工程还原结果已位于 obj/project.assets.json");
                lines.Add("Layer 3/5  COPY . . ; RUN dotnet publish -c Release -o /app/publish");
                lines.Add("           → 本机等价: dotnet build Net8/IndustrialGateway.Net8.sln -c Release");
                lines.Add("Layer 4/5  FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final");
                lines.Add("           → 本机等价: DOTNET_ROLL_FORWARD=Major 用本机运行时加载 net8.0 程序集");
                lines.Add("Layer 5/5  ENTRYPOINT [\"dotnet\", \"IndustrialGateway.CollectorService.dll\"]");
                lines.Add("           → 本机等价: dotnet <Release>/net8.0/IndustrialGateway.CollectorService.dll");
                lines.Add("");
                lines.Add("=== 模拟 docker build -f docker/linux/Dockerfile.api . ===");
                lines.Add("最终镜像基于 mcr.microsoft.com/dotnet/aspnet:8.0，入口为 IndustrialGateway.WebApi.dll");
            }
            else
            {
                lines.Add("=== 模拟 docker build -f docker/windows/Dockerfile.collector . ===");
                lines.Add("Layer 1/4  FROM mcr.microsoft.com/dotnet/framework/runtime:4.8");
                lines.Add("           → 本机等价: 已安装的 .NET Framework 4.8 运行时");
                lines.Add("Layer 2/4  COPY publish/ C:/app/");
                lines.Add("           → 本机等价: Framework48 解决方案的 bin/Release/net48 输出");
                lines.Add("Layer 3/4  WORKDIR C:/app");
                lines.Add("Layer 4/4  ENTRYPOINT [\"IndustrialGateway.CollectorService.exe\"]");
                lines.Add("           → 本机等价: 直接启动该 .exe，主进程前台阻塞");
                lines.Add("");
                lines.Add("=== 模拟 docker build -f docker/windows/Dockerfile.api . ===");
                lines.Add("最终镜像同样基于 .NET Framework 4.8，入口为 IndustrialGateway.WebApi.exe (OWIN)");
            }
            return lines;
        }

        private static string GetSdkVersion()
        {
            try
            {
                string root = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "dotnet", "sdk");
                if (Directory.Exists(root))
                {
                    var dirs = Directory.GetDirectories(root);
                    if (dirs.Length > 0) return Path.GetFileName(dirs[dirs.Length - 1]);
                }
            }
            catch (Exception) { }
            return "已安装";
        }
    }
}
