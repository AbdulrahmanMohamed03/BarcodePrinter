// ============================================================
// Helpers/ExcelReader.cs — Read and validate the Excel file
// ============================================================
using BarcodePrinter.Models;
using OfficeOpenXml;

namespace BarcodePrinter.Helpers;

/// <summary>
/// Reads an .xlsx file using EPPlus and returns a list of BarcodeRow objects.
/// Column A = Barcode (string), Column B = Quantity (integer).
/// Rows with errors are included with IsValid=false so the UI can display them.
/// </summary>
public static class ExcelReader
{
    /// <summary>
    /// Parse the Excel file at <paramref name="filePath"/>.
    /// Supports two formats:
    ///   2-column: Column A = Barcode, Column B = Quantity   (legacy format)
    ///   3-column: Column A = Name,    Column B = Barcode, Column C = Quantity
    /// Auto-detects 3-column format when column C contains non-empty data.
    /// </summary>
    /// <param name="filePath">Full path to the .xlsx file.</param>
    /// <returns>List of parsed rows (valid + invalid).</returns>
    /// <exception cref="InvalidOperationException">Thrown when the file is empty or unreadable.</exception>
    public static List<BarcodeRow> Read(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException("Excel file not found.", filePath);

        var rows = new List<BarcodeRow>();

        using var package = new ExcelPackage(new FileInfo(filePath));

        if (package.Workbook.Worksheets.Count == 0)
            throw new InvalidOperationException("The Excel file contains no worksheets.");

        // Always read the first worksheet
        var ws = package.Workbook.Worksheets[0];

        int lastRow = ws.Dimension?.End.Row ?? 0;
        if (lastRow < 1)
            throw new InvalidOperationException("The worksheet is empty.");

        // Detect if row 1 is a header row (non-numeric value in column B)
        int startRow = 1;
        var cellB1 = ws.Cells[1, 2].Text.Trim();
        if (!int.TryParse(cellB1, out _) && !string.IsNullOrWhiteSpace(cellB1))
        {
            // Looks like a header — skip row 1
            startRow = 2;
            Logger.Info("Detected header row in Excel, starting from row 2.");
        }

        // ── Auto-detect 3-column format ───────────────────────
        // If any data row has a non-empty column C that is a valid positive integer,
        // treat the file as: A=Name, B=Barcode, C=Quantity.
        // Otherwise, fall back to: A=Barcode, B=Quantity.
        bool hasNameColumn = false;
        for (int r = startRow; r <= lastRow; r++)
        {
            var col3 = ws.Cells[r, 3].Text.Trim();
            if (!string.IsNullOrWhiteSpace(col3))
            {
                hasNameColumn = true;
                break;
            }
        }
        if (hasNameColumn)
            Logger.Info("Detected 3-column Excel format: Name | Barcode | Quantity.");
        else
            Logger.Info("Using 2-column Excel format: Barcode | Quantity.");

        for (int r = startRow; r <= lastRow; r++)
        {
            string name, barcode, qtyText;

            if (hasNameColumn)
            {
                name    = ws.Cells[r, 1].Text.Trim();
                barcode = ws.Cells[r, 2].Text.Trim();
                qtyText = ws.Cells[r, 3].Text.Trim();
            }
            else
            {
                name    = string.Empty;
                barcode = ws.Cells[r, 1].Text.Trim();
                qtyText = ws.Cells[r, 2].Text.Trim();
            }

            // Skip completely blank rows silently
            if (string.IsNullOrWhiteSpace(barcode) && string.IsNullOrWhiteSpace(qtyText))
                continue;

            var row = new BarcodeRow { RowNumber = r, Name = name };

            // ── Validate barcode ─────────────────────────────
            if (string.IsNullOrWhiteSpace(barcode))
            {
                row.IsValid = false;
                row.ValidationError = "Barcode is empty";
                rows.Add(row);
                continue;
            }

            // Code128 supports ASCII 32-126 — warn on out-of-range characters
            bool hasBadChars = barcode.Any(c => c < 32 || c > 126);
            row.Barcode = barcode;

            // ── Validate quantity ────────────────────────────
            if (!int.TryParse(qtyText, out int qty) || qty <= 0)
            {
                row.IsValid = false;
                row.ValidationError = string.IsNullOrWhiteSpace(qtyText)
                    ? "Quantity is empty"
                    : $"Invalid quantity '{qtyText}' (must be a positive integer)";
                rows.Add(row);
                continue;
            }

            row.Quantity = qty;
            row.IsValid  = true;

            if (hasBadChars)
            {
                row.ValidationError = "Warning: barcode contains non-ASCII characters";
                Logger.Warn($"Row {r}: barcode '{barcode}' has non-standard characters.");
            }

            rows.Add(row);
        }

        Logger.Info($"Excel read complete. Total rows: {rows.Count}, " +
                    $"Valid: {rows.Count(r => r.IsValid)}, Invalid: {rows.Count(r => !r.IsValid)}");

        return rows;
    }
}
