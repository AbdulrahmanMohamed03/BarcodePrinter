// ============================================================
// Models/LabelSettings.cs
// ============================================================
namespace BarcodePrinter.Models;

/// <summary>
/// اختيار مقاس اللابل ونمط الطباعة.
/// Classic   = النمط الأصلي (خانة واحدة أو خانتان فوق بعض) — بدون تغيير.
/// Single25x50 = مقاس 2.5×5 سم: لابل واحد 25×50 مم (اسم + باركود + رقم).
/// Split25x38  = مقاس 25×38 Split: لابلان جنباً لبعض (25×38 مم كل منهما).
/// </summary>
public enum LabelSizeMode
{
    Classic,        // النمط الأصلي — يستخدم DoubleRow + أبعاد LabelWidth/Height
    Single25x50,    // 2.5×5 سم: لابل واحد مع اسم وباركود ورقم
    Split25x38      // 25×38 Split: لابلان جنباً لبعض على ورق 50×38 مم
}

public class LabelSettings
{
    // ── مقاس اللابل المختار ──────────────────────────────────
    /// <summary>
    /// وضع الطباعة المختار.
    /// القيمة الافتراضية Classic تحافظ على السلوك الأصلي تماماً.
    /// </summary>
    public LabelSizeMode SizeMode { get; set; } = LabelSizeMode.Classic;

    // ── وضع الطباعة (Classic فقط) ────────────────────────────
    /// <summary>خانتان فوق بعض في نفس اللابل (Classic mode فقط)</summary>
    public bool DoubleRow { get; set; } = true;

    // ── أبعاد اللابل الكاملة بالملليمتر (Classic mode فقط) ───
    public int LabelWidthMm  { get; set; } = 80;   // 8 سم
    public int LabelHeightMm { get; set; } = 20;   // 2 سم
    public int GapMm         { get; set; } = 3;

    // ── موضع الباركود داخل الخانة (نقط، 8 نقطة = 1 مم) ──────

    /// <summary>
    /// هامش Y من أعلى الخانة للباركود.
    /// </summary>
    public int MarginY { get; set; } = 4;

    /// <summary>ارتفاع الباركود (نقط) للـ Classic mode</summary>
    public int BarcodeHeight { get; set; } = 48;

    /// <summary>طباعة الرقم تحت الباركود</summary>
    public bool PrintHumanReadable { get; set; } = true;

    // ── إعدادات الطابعة ──────────────────────────────────────
    public int Speed     { get; set; } = 2;
    public int Darkness  { get; set; } = 8;
    public int Direction { get; set; } = 1;

    // ── حسابات مشتقة (Classic mode) ──────────────────────────
    private const int DotsPerMm = 8;

    /// <summary>Y الخانة العليا = الهامش من الأعلى</summary>
    public int TopRowY => MarginY;

    /// <summary>
    /// Y الخانة السفلى = نصف ارتفاع اللابل بالنقط + نفس الهامش
    /// مثال: (20مم / 2) × 8 = 80 نقطة + MarginY
    /// </summary>
    public int BottomRowY => (LabelHeightMm / 2) * DotsPerMm + MarginY;
}
