using ClassLibrary.Common;
using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Timers;
using System.Web.Http;
using System.Web.Http.SelfHost;

namespace ClassLibrary
{
    public class MainCore
    {
        //private const int MF_BYCOMMAND = 0x00000000;
        //public const int SC_CLOSE = 0xF060;

        //[DllImport("user32.dll")]
        //public static extern int DeleteMenu(IntPtr hMenu, int nPosition, int wFlags);

        //[DllImport("user32.dll")]
        //private static extern IntPtr GetSystemMenu(IntPtr hWnd, bool bRevert);

        //[DllImport("kernel32.dll", ExactSpelling = true)]
        //private static extern IntPtr GetConsoleWindow();


        public void Main()
        {
            try
            {
                //DeleteMenu(GetSystemMenu(GetConsoleWindow(), false), SC_CLOSE, MF_BYCOMMAND);

                string PORT = EditAppConfig.GetSetting("API_HostPort");
                //string PORT = "202";
                var config = new HttpSelfHostConfiguration($@"http://localhost:{PORT}");
                config.MaxReceivedMessageSize = 2147483647;

                config.MapHttpAttributeRoutes();

                config.Routes.MapHttpRoute(
                    name: "DefaultApi",
                    routeTemplate: "api/{controller}/{id}",
                    defaults: new { id = RouteParameter.Optional }
                );

                // var JsonpFormatter = new JsonMediaTypeFormatter(config.Formatters.JsonFormatter);
                // config.Formatters.Insert(0, JsonpFormatter);

               // EnableCorsAttribute cors = new EnableCorsAttribute("*", "*", "*");
               // config.EnableCors(cors);


                //StartWebSocket();
                HttpSelfHostServer server = new HttpSelfHostServer(config);
                server.OpenAsync().Wait();
                ColorConsole.WriteLine("Web API is started now on port " + PORT);
            }
            catch (Exception ex)
            {
                ColorConsole.Error("\n" + ex.ToString());
            }
        }
    }
}
