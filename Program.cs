// ============================================================
// Program.cs — Application Entry Point
// ============================================================
using System.Runtime.InteropServices;

namespace BarcodePrinter;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        // Enable high-DPI support for modern displays
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // EPPlus license context (non-commercial)
        OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;

        // Global exception handling — log instead of crash
        Application.ThreadException += (s, e) =>
        {
            Logger.Error("Unhandled UI thread exception", e.Exception);
            MessageBox.Show(
                $"An unexpected error occurred:\n{e.Exception.Message}",
                "Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        };

        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                Logger.Error("Unhandled AppDomain exception", ex);
        };

        Application.Run(new MainForm());
    }
}
