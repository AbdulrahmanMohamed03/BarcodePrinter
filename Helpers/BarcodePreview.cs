// ============================================================
// Helpers/BarcodePreview.cs — Generate barcode preview images
// ============================================================
using ZXing;
using ZXing.Common;
using ZXing.Windows.Compatibility;

namespace BarcodePrinter.Helpers;

/// <summary>
/// Generates Code128 barcode preview images using ZXing.Net.
/// Used for the optional barcode preview panel in the UI.
/// </summary>
public static class BarcodePreview
{
    /// <summary>
    /// Render a Code128 barcode as a Bitmap.
    /// Returns null if the barcode value is invalid.
    /// </summary>
    /// <param name="barcodeValue">The data to encode.</param>
    /// <param name="width">Image width in pixels.</param>
    /// <param name="height">Image height in pixels.</param>
    public static Bitmap? Render(string barcodeValue, int width = 300, int height = 100)
    {
        if (string.IsNullOrWhiteSpace(barcodeValue))
            return null;

        try
        {
            var writer = new BarcodeWriter<Bitmap>
            {
                Format  = BarcodeFormat.CODE_128,
                Options = new EncodingOptions
                {
                    Width  = width,
                    Height = height,
                    Margin = 5,
                    PureBarcode = false  // include human-readable text
                },
                Renderer = new BitmapRenderer()
            };

            return writer.Write(barcodeValue);
        }
        catch (Exception ex)
        {
            Logger.Warn($"BarcodePreview.Render failed for '{barcodeValue}': {ex.Message}");
            return null;
        }
    }
}
