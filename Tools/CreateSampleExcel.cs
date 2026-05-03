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

using var pkg = new ExcelPackage();
var ws = pkg.Workbook.Worksheets.Add("Barcodes");

// Header row
ws.Cells[1, 1].Value = "Barcode";
ws.Cells[1, 2].Value = "Quantity";
ws.Row(1).Style.Font.Bold = true;
ws.Row(1).Style.Fill.PatternType = ExcelFillStyle.Solid;
ws.Row(1).Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.FromArgb(0, 112, 192));
ws.Row(1).Style.Font.Color.SetColor(System.Drawing.Color.White);

// Test data
var data = new (string barcode, int qty)[]
{
    ("1234567890128", 3),   // single barcode × 3
    ("PROD-A100",     5),   // alphanumeric
    ("PROD-A101",     2),
    ("PROD-A102",     1),
    ("9876543210987", 10),  // large quantity
    ("",              2),   // invalid: empty barcode
    ("PROD-A103",     0),   // invalid: zero quantity
    ("PROD-A104",    -1),   // invalid: negative
    ("PROD-A105",     3),
    ("VALID-001",     4),
};

for (int i = 0; i < data.Length; i++)
{
    ws.Cells[i + 2, 1].Value = data[i].barcode;
    ws.Cells[i + 2, 2].Value = data[i].qty;
}

ws.Cells.AutoFitColumns(10, 50);
ws.Column(2).Width = 12;

pkg.SaveAs(new FileInfo("SampleBarcodes.xlsx"));
Console.WriteLine("SampleBarcodes.xlsx created.");
*/
