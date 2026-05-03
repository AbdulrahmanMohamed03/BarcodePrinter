// ============================================================
// Tools/CreateSampleExcel.cs — Standalone script to generate sample.xlsx
// Run: dotnet script CreateSampleExcel.csx  (or add as a unit test)
// ============================================================
// 
// This file is provided as reference. The actual sample Excel is committed
// as SampleBarcodes.xlsx in the project root.
// 
// To regenerate, uncomment the Main() and compile as a console app.
// ============================================================

/*
using OfficeOpenXml;
using OfficeOpenXml.Style;

OfficeOpenXml.ExcelPackage.LicenseContext = OfficeOpenXml.LicenseContext.NonCommercial;

// ── 1. Legacy 2-column format (Classic mode) ─────────────────
using (var pkg = new ExcelPackage())
{
    var ws = pkg.Workbook.Worksheets.Add("Barcodes");

    ws.Cells[1, 1].Value = "Barcode";
    ws.Cells[1, 2].Value = "Quantity";
    ws.Row(1).Style.Font.Bold = true;
    ws.Row(1).Style.Fill.PatternType = ExcelFillStyle.Solid;
    ws.Row(1).Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(0, 112, 192));
    ws.Row(1).Style.Font.Color.SetColor(System.Drawing.Color.White);

    var data = new (string barcode, int qty)[]
    {
        ("1234567890128", 3),
        ("PROD-A100",     5),
        ("PROD-A101",     2),
        ("9876543210987", 4),
        ("VALID-001",     3),
    };

    for (int i = 0; i < data.Length; i++)
    {
        ws.Cells[i + 2, 1].Value = data[i].barcode;
        ws.Cells[i + 2, 2].Value = data[i].qty;
    }

    ws.Cells.AutoFitColumns(10, 50);
    pkg.SaveAs(new FileInfo("SampleBarcodes.xlsx"));
    Console.WriteLine("SampleBarcodes.xlsx created (2-column Classic format).");
}

// ── 2. New 3-column format (Single25x50 / Split25x38 modes) ──
using (var pkg = new ExcelPackage())
{
    var ws = pkg.Workbook.Worksheets.Add("Barcodes");

    // Header row
    ws.Cells[1, 1].Value = "Name";
    ws.Cells[1, 2].Value = "Barcode";
    ws.Cells[1, 3].Value = "Quantity";
    ws.Row(1).Style.Font.Bold = true;
    ws.Row(1).Style.Fill.PatternType = ExcelFillStyle.Solid;
    ws.Row(1).Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(0, 112, 192));
    ws.Row(1).Style.Font.Color.SetColor(System.Drawing.Color.White);

    // Sample data with names (Arabic and English)
    var data = new (string name, string barcode, int qty)[]
    {
        ("Laptop Cable",   "1234567890128", 3),
        ("USB Charger",    "PROD-A100",     5),
        ("كابل شحن",       "PROD-A101",     2),   // Arabic: Charging Cable
        ("شاشة 24 بوصة",  "9876543210987", 4),   // Arabic: 24-inch Monitor
        ("Wireless Mouse", "VALID-001",     3),
    };

    for (int i = 0; i < data.Length; i++)
    {
        ws.Cells[i + 2, 1].Value = data[i].name;
        ws.Cells[i + 2, 2].Value = data[i].barcode;
        ws.Cells[i + 2, 3].Value = data[i].qty;
    }

    ws.Cells.AutoFitColumns(10, 50);
    pkg.SaveAs(new FileInfo("SampleBarcodesWithNames.xlsx"));
    Console.WriteLine("SampleBarcodesWithNames.xlsx created (3-column format with Name).");
}
*/
