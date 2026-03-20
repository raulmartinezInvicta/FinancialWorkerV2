using System;
using System.IO;

namespace NavPostingWorker
{
    public static class LogWriter
        {
            private static string m_exePath = string.Empty;

            public static void DeleteOldLogs() {
                //Delete Old Log Files
                string[] files = Directory.GetFiles(".\\log\\");
                foreach (string file in files)
                {
                FileInfo fi = new FileInfo(file);
                if (fi.CreationTime < DateTime.Now.AddDays(-7))
                    fi.Delete();                        
                }
            }
            public static void LogWrite(string logMessage)
            {
                string filename = DateTime.Now.ToString("yyyy-MM-dd");

                try
                {
                    using (StreamWriter w = File.AppendText( ".\\log\\" + filename+"-log.txt")) {
                        w.Write("\r\nLog Entry : ");
                        w.WriteLine("{0} {1}", DateTime.Now.ToLongTimeString(),DateTime.Now.ToLongDateString());
                        w.WriteLine("  :");
                        w.WriteLine("  :{0}", logMessage);
                        w.WriteLine("-------------------------------");
                    }
                    System.Threading.Thread.Sleep(1000);
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                }

            }

        }

}