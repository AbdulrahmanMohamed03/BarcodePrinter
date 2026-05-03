// ============================================================
// Models/LabelSettings.cs
// ============================================================
namespace BarcodePrinter.Models;

public class LabelSettings
{
    // ── وضع الطباعة ─────────────────────────────────────────
    /// <summary>خانتان فوق بعض في نفس اللابل</summary>
    public bool DoubleRow { get; set; } = true;

    // ── أبعاد اللابل الكاملة بالملليمتر ─────────────────────
    public int LabelWidthMm  { get; set; } = 80;   // 4 سم
    public int LabelHeightMm { get; set; } = 20;   // 2 سم
    public int GapMm         { get; set; } = 3;

    // ── موضع الباركود داخل الخانة (نقط، 8 نقطة = 1 مم) ──────

    /// <summary>
    /// هامش Y من أعلى الخانة للباركود.
    /// الخانة ارتفاعها 10مم = 80 نقطة.
    /// الباركود ارتفاعه BarcodeHeight نقطة.
    /// لو حابب تتمركز رأسياً:
    ///   TopRowY = (80 - BarcodeHeight - TextHeight) / 2
    /// بس بنسيبه صغير عشان الرقم يدخل تحته.
    /// </summary>
    public int MarginY { get; set; } = 4;

    /// <summary>ارتفاع الباركود (نقط) — الخانة 80 نقطة، خلي الباركود أقل من 55</summary>
    public int BarcodeHeight { get; set; } = 48;

    /// <summary>طباعة الرقم تحت الباركود</summary>
    public bool PrintHumanReadable { get; set; } = true;

    // ── إعدادات الطابعة ──────────────────────────────────────
    public int Speed     { get; set; } = 2;
    public int Darkness  { get; set; } = 8;
    public int Direction { get; set; } = 1;

    // ── حسابات مشتقة ─────────────────────────────────────────
    private const int DotsPerMm = 8;

    /// <summary>Y الخانة العليا = الهامش من الأعلى</summary>
    public int TopRowY => MarginY;

    /// <summary>
    /// Y الخانة السفلى = نصف ارتفاع اللابل بالنقط + نفس الهامش
    /// مثال: (20مم / 2) × 8 = 80 نقطة + MarginY
    /// </summary>
    public int BottomRowY => (LabelHeightMm / 2) * DotsPerMm + MarginY;
}
