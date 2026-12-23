using System.Web.Http;
using Microsoft.Owin;
using Owin;

[assembly: OwinStartup(typeof(IndustrialGateway.WebApi.Startup))]

namespace IndustrialGateway.WebApi
{
    /// <summary>
    /// .NET Framework 4.8 下用 OWIN 自宿主承载 Web API 2，无需 IIS。
    /// </summary>
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            var config = new HttpConfiguration();
            config.MapHttpAttributeRoutes();
            config.Routes.MapHttpRoute(
                "DefaultApi",
                "api/{controller}/{action}/{id}",
                new { id = RouteParameter.Optional });
            app.UseWebApi(config);
        }
    }
}
