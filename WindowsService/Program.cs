using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.ServiceProcess;
using System.Text;
using System.Threading.Tasks;

using ClassLibrary;
using ClassLibrary.Common;

namespace WindowsService
{

    internal static class Program
    {
        /// <summary>
        /// Author: DaTdP<br/>
        /// Document update: 2023-08-05<br/>
        /// Define service info
        /// </summary>
        
        public static string App_Description = "[MKAC] Description";
        public static string API_ServiceName = "[MKAC] MES Core service";

        /// <summary>
        /// Author: DaTdP<br/>
        /// Document update: 2023-08-05<br/>
        /// Main start program<br/>
        /// </summary>
        ///
        /// <param name="args">Argument in call *.exe</param>
        public static void Main(string[] args)
        {
            System.IO.Directory.SetCurrentDirectory(System.AppDomain.CurrentDomain.BaseDirectory); // Gán path thư mục app thực thế vào CurrentDirectory. Nếu không gán sẽ tự lấy thư mục C:\Windows\System32

            if (args.FirstOrDefault()?.ToUpper() == "/CONSOLE" || EditAppConfig.GetSetting("ShowConsole").ToUpper() == "TRUE")
                RunAsConsole();
            else
                RunAsService();
        }

        private static void RunAsConsole()
        {
            Service service = new Service();
            service.StartService("Service");
            Console.ReadKey();
            service.Stop();
        }

        private static void RunAsService()
        {
            ServiceBase[] ServicesToRun;
            ServicesToRun = new ServiceBase[]
            {
                new Service()
            };
            ServiceBase.Run(ServicesToRun);
        }
    }
}
