using System;
using System.IO;
using System.Windows.Forms;

namespace ReNombra
{
    static class Program
    {
        public static string StartupLogPath => Path.Combine(Path.GetTempPath(), "ReNombra-inicio.txt");

        public static void LogStartup(string msg)
        {
            try { File.AppendAllText(StartupLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {msg}\r\n"); }
            catch { }
        }

        [STAThread]
        static void Main()
        {
            LogStartup("Main: inicio");
            Application.ThreadException += (_, e) =>
            {
                LogStartup("ERROR: " + e.Exception);
                MessageBox.Show("ReNombra tuvo un error:\n\n" + e.Exception.Message +
                    "\n\nEl detalle quedo en:\n" + StartupLogPath,
                    "ReNombra - error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            try
            {
                ApplicationConfiguration.Initialize();
                Application.SetHighDpiMode(HighDpiMode.SystemAware);
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                LogStartup("Main: abriendo ventana principal");
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                LogStartup("ERROR FATAL: " + ex);
                MessageBox.Show("ReNombra no pudo arrancar:\n\n" + ex.Message +
                    "\n\nEl detalle quedo en:\n" + StartupLogPath,
                    "ReNombra - error al arrancar", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
