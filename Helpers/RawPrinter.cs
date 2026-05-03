// ============================================================
// Helpers/RawPrinter.cs — Send RAW bytes directly to a Windows printer
// ============================================================
using System.Runtime.InteropServices;
using System.Text;

namespace BarcodePrinter.Helpers;

/// <summary>
/// Sends raw data (TSPL commands) directly to a printer via the Windows
/// spooler API (winspool.drv). This bypasses GDI and the Windows printer
/// driver rendering pipeline, which is required for TSPL label printers.
/// 
/// Based on Microsoft KB 322091 "How to send raw data to a printer by
/// using Visual C# .NET".
/// </summary>
public static class RawPrinter
{
    // ── Native structs ───────────────────────────────────────

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DOCINFOW
    {
        [MarshalAs(UnmanagedType.LPWStr)] public string pDocName;
        [MarshalAs(UnmanagedType.LPWStr)] public string? pOutputFile;
        [MarshalAs(UnmanagedType.LPWStr)] public string pDataType;
    }

    // ── P/Invoke declarations ────────────────────────────────

    [DllImport("winspool.drv", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool OpenPrinter(string pPrinterName,
        out IntPtr phPrinter, IntPtr pDefault);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool ClosePrinter(IntPtr hPrinter);

    [DllImport("winspool.drv", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern int StartDocPrinter(IntPtr hPrinter,
        int level, ref DOCINFOW di);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool EndDocPrinter(IntPtr hPrinter);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool StartPagePrinter(IntPtr hPrinter);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool EndPagePrinter(IntPtr hPrinter);

    [DllImport("winspool.drv", SetLastError = true)]
    private static extern bool WritePrinter(IntPtr hPrinter,
        IntPtr pBytes, int dwCount, out int dwWritten);

    // ── Public API ───────────────────────────────────────────

    /// <summary>
    /// Send a TSPL string to the named printer as raw bytes (Windows-1252).
    /// </summary>
    /// <param name="printerName">Exact Windows printer name (as shown in Control Panel).</param>
    /// <param name="tsplCommands">TSPL command string.</param>
    /// <exception cref="InvalidOperationException">Thrown when the printer cannot be opened or data cannot be sent.</exception>
    public static void SendRaw(string printerName, string tsplCommands)
    {
        SaveCommandsToFile(tsplCommands);
        // استخدام UTF-8 لدعم النص العربي في أوامر TSPL.
        // طابعة TSC مع Firmware حديث تدعم UTF-8 عند استخدام CODEPAGE utf-8.
        // الأوامر والبيانات ASCII (SIZE, GAP, BARCODE...) لا تتأثر بالترميز.
        byte[] bytes = Encoding.UTF8.GetBytes(tsplCommands);
        SendRawBytes(printerName, bytes);
    }


    /// <summary>
    /// يحفظ أوامر TSPL في ملف .txt بجانب الـ .exe للمراجعة والـ debugging.
    /// اسم الملف: tspl_log_yyyy-MM-dd_HH-mm-ss.txt
    /// </summary>
    public static void SaveCommandsToFile(string tsplCommands)
    {
        try
        {
            string folder = AppDomain.CurrentDomain.BaseDirectory;
            string fileName = $"tspl_log.txt";
            string fullPath = Path.Combine(folder, fileName);

            File.WriteAllText(fullPath, tsplCommands, Encoding.UTF8);
            Logger.Info($"TSPL commands saved to: {fullPath}");
        }
        catch (Exception ex)
        {
            Logger.Warn($"Could not save TSPL log: {ex.Message}");
        }
    }
    /// <summary>
    /// Send raw bytes to the printer. Use this overload when you have
    /// pre-encoded data.
    /// </summary>
    public static void SendRawBytes(string printerName, byte[] data)
    {
        Logger.Info($"Opening printer: {printerName}");

        if (!OpenPrinter(printerName, out IntPtr hPrinter, IntPtr.Zero))
        {
            int err = Marshal.GetLastWin32Error();
            throw new InvalidOperationException(
                $"Cannot open printer '{printerName}'. " +
                $"Win32 error {err}: {GetWin32Message(err)}\n\n" +
                "Make sure the printer is installed and the name matches exactly.");
        }

        try
        {
            var di = new DOCINFOW
            {
                pDocName   = "Barcode Batch Print",
                pOutputFile = null,
                pDataType  = "RAW"   // Critical: tells spooler not to render
            };

            if (StartDocPrinter(hPrinter, 1, ref di) == 0)
            {
                int err = Marshal.GetLastWin32Error();
                throw new InvalidOperationException(
                    $"StartDocPrinter failed. Win32 error {err}: {GetWin32Message(err)}");
            }

            try
            {
                if (!StartPagePrinter(hPrinter))
                {
                    int err = Marshal.GetLastWin32Error();
                    throw new InvalidOperationException(
                        $"StartPagePrinter failed. Win32 error {err}: {GetWin32Message(err)}");
                }

                try
                {
                    // Pin the byte array so the GC won't move it during the P/Invoke call
                    var handle = GCHandle.Alloc(data, GCHandleType.Pinned);
                    try
                    {
                        IntPtr ptr = handle.AddrOfPinnedObject();
                        if (!WritePrinter(hPrinter, ptr, data.Length, out int written))
                        {
                            int err = Marshal.GetLastWin32Error();
                            throw new InvalidOperationException(
                                $"WritePrinter failed after writing {written}/{data.Length} bytes. " +
                                $"Win32 error {err}: {GetWin32Message(err)}");
                        }
                        Logger.Info($"WritePrinter: sent {written} bytes to '{printerName}'.");
                    }
                    finally
                    {
                        handle.Free();
                    }
                }
                finally
                {
                    EndPagePrinter(hPrinter);
                }
            }
            finally
            {
                EndDocPrinter(hPrinter);
            }
        }
        finally
        {
            ClosePrinter(hPrinter);
        }
    }

    /// <summary>
    /// Returns a list of all installed printer names on this machine.
    /// </summary>
    public static string[] GetInstalledPrinters()
    {
        var printers = new List<string>();
        foreach (string p in System.Drawing.Printing.PrinterSettings.InstalledPrinters)
            printers.Add(p);
        return printers.ToArray();
    }

    // ── Private helpers ──────────────────────────────────────

    private static string GetWin32Message(int errorCode)
    {
        try
        {
            return new System.ComponentModel.Win32Exception(errorCode).Message;
        }
        catch
        {
            return $"(unknown error {errorCode})";
        }
    }
}
