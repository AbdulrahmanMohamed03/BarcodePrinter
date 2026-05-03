// ============================================================
// Models/BarcodeRow.cs — Data model for a single Excel row
// ============================================================
namespace BarcodePrinter.Models;

/// <summary>
/// Represents one row from the Excel file: a barcode value + print quantity.
/// </summary>
public class BarcodeRow
{
    /// <summary>Row number in Excel (1-based), used for error reporting.</summary>
    public int RowNumber { get; set; }

    /// <summary>
    /// اسم المنتج / العنصر — اختياري.
    /// يُقرأ من عمود A في Excel عندما يكون الملف ثلاثي الأعمدة
    /// (الاسم | الباركود | الكمية).
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The barcode string (Code128 compatible).</summary>
    public string Barcode { get; set; } = string.Empty;

    /// <summary>Number of times this label should be printed.</summary>
    public int Quantity { get; set; }

    /// <summary>True if this row passed validation.</summary>
    public bool IsValid { get; set; }

    /// <summary>Human-readable validation error, empty when valid.</summary>
    public string ValidationError { get; set; } = string.Empty;

    public override string ToString() =>
        $"Row {RowNumber}: Name={Name}, Barcode={Barcode}, Qty={Quantity}, Valid={IsValid}";
}
