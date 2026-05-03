// ============================================================
// Helpers/TsplBuilder.cs
// ============================================================
//
// ── Classic Mode (unchanged) ─────────────────────────────────
// اللابل الكبيرة: 80×20 مم (8×2 سم)
// خانتان فوق بعض، كل واحدة 80×10 مم:
//
//  ┌──────────────────────────────────────┐
//  │   [  BARCODE #1 في النص           ] │  Y=0..9مم
//  │           1234567890128              │
//  ├──────────────────────────────────────┤
//  │   [  BARCODE #2 في النص           ] │  Y=10..19مم
//  │           1234567890128              │
//  └──────────────────────────────────────┘
//
// ── Single25x50 Mode (2.5×5 سم) ─────────────────────────────
// لابل واحد 25×50 مم، يحتوي:
//  ┌────────────────────┐
//  │   اسم المنتج       │  ← TEXT، محاذاة وسط، خط "0" تكيفي
//  │  ┌──────────────┐  │
//  │  │  ████ ██ ██  │  │  ← BARCODE Code128، محاذاة وسط
//  │  └──────────────┘  │
//  │   1234567890128    │  ← Human-Readable (BARCODE readable=2)
//  └────────────────────┘
//
// ── Split25x38 Mode (25×38 Split) ────────────────────────────
// وسيلة إعلام 50×38 مم = لابلان جنباً لبعض، كل منهما 25×38 مم:
//
//  ┌──────────────┬──────────────┐
//  │  اسم المنتج  │  اسم المنتج  │  ← سطر الاسم (مركز في كل خانة)
//  │  ┌────────┐  │  ┌────────┐  │
//  │  │BARCODE │  │  │BARCODE │  │  ← باركود مركز في الخانة
//  │  └────────┘  │  └────────┘  │
//  │  1234567890  │  1234567890  │  ← الرقم تحت الباركود
//  └──────────────┴──────────────┘
//   ←── 25 مم ──→ ←── 25 مم ──→
//       الخانة اليسرى    الخانة اليمنى
//
// ملاحظات المقاسات (TDP-225 @ 203 DPI = 8 نقطة/مم):
//   25 مم = 200 نقطة
//   38 مم = 304 نقطة
//   50 مم = 400 نقطة
// ============================================================
using System.Text;
using BarcodePrinter.Models;

namespace BarcodePrinter.Helpers;

public static class TsplBuilder
{
    private const int DotsPerMm = 8;  // 203 DPI = 8 dots/mm

    // ──────────────────────────────────────────────────────
    // الواجهة الرئيسية — توزيع على الأوضاع
    // ──────────────────────────────────────────────────────

    public static string BuildBatch(IEnumerable<BarcodeRow> rows, LabelSettings s)
    {
        var valid = rows.Where(r => r.IsValid).ToList();
        var sb    = new StringBuilder();

        switch (s.SizeMode)
        {
            case LabelSizeMode.Split25x38:
                BuildSplit25x38Batch(sb, valid, s);
                break;

            case LabelSizeMode.Single25x50:
                BuildSingle25x50Batch(sb, valid, s);
                break;

            default:  // Classic — لا تغيير
                if (s.DoubleRow)
                    BuildDoubleRowBatch(sb, valid, s);
                else
                    BuildSingleRowBatch(sb, valid, s);
                break;
        }

        Logger.Info($"TSPL batch: {valid.Count} rows, sizeMode={s.SizeMode}");
        return sb.ToString();
    }

    public static string BuildLabel(BarcodeRow row, LabelSettings s)
    {
        // للاستخدام في single-row mode فقط (Classic)
        var sb       = new StringBuilder();
        int readable = s.PrintHumanReadable ? 2 : 0;
        AppendHeaderClassic(sb, s);
        sb.AppendLine("CLS");
        sb.AppendLine(BarcodeCmd(s, s.TopRowY, row.Barcode, readable));
        sb.AppendLine($"PRINT {row.Quantity},1");
        sb.AppendLine();
        return sb.ToString();
    }

    // ──────────────────────────────────────────────────────
    // Classic Double-Row (unchanged)
    // ──────────────────────────────────────────────────────

    private static void BuildDoubleRowBatch(StringBuilder sb,
        List<BarcodeRow> rows, LabelSettings s)
    {
        var queue = new Queue<string>();
        foreach (var row in rows)
            for (int i = 0; i < row.Quantity; i++)
                queue.Enqueue(row.Barcode);

        if (queue.Count % 2 != 0)
            queue.Enqueue(string.Empty);

        int readable = s.PrintHumanReadable ? 2 : 0;

        while (queue.Count > 0)
        {
            string top    = queue.Dequeue();
            string bottom = queue.Dequeue();

            AppendHeaderClassic(sb, s);
            sb.AppendLine("CLS");

            if (!string.IsNullOrEmpty(top))
                sb.AppendLine(BarcodeCmd(s, s.TopRowY, top, readable));

            if (!string.IsNullOrEmpty(bottom))
                sb.AppendLine(BarcodeCmd(s, s.BottomRowY, bottom, readable));

            sb.AppendLine("PRINT 1,1");
            sb.AppendLine();
        }
    }

    // ──────────────────────────────────────────────────────
    // Classic Single-Row (unchanged)
    // ──────────────────────────────────────────────────────

    private static void BuildSingleRowBatch(StringBuilder sb,
        List<BarcodeRow> rows, LabelSettings s)
    {
        int readable = s.PrintHumanReadable ? 2 : 0;
        foreach (var row in rows)
        {
            AppendHeaderClassic(sb, s);
            sb.AppendLine("CLS");
            sb.AppendLine(BarcodeCmd(s, s.TopRowY, row.Barcode, readable));
            sb.AppendLine($"PRINT {row.Quantity},1");
            sb.AppendLine();
        }
    }

    // ──────────────────────────────────────────────────────
    // Classic BarcodeCmd (unchanged)
    // ──────────────────────────────────────────────────────

    private static string BarcodeCmd(LabelSettings s, int rowTopDots, string data, int readable)
    {
        const int NarrowBar      = 2;
        const int TextHeightDots = 16;

        int labelWidthDots = s.LabelWidthMm * DotsPerMm;
        int modules          = 11 * (data.Length + 3) + 2;
        int barcodeWidthDots = modules * NarrowBar;

        int maxWidth = labelWidthDots - 16;
        if (barcodeWidthDots > maxWidth)
            barcodeWidthDots = maxWidth;

        int x = (labelWidthDots - barcodeWidthDots) / 2;
        x = Math.Max(4, x);

        int slotHeightDots = (s.LabelHeightMm / 2) * DotsPerMm;
        int contentHeight  = s.BarcodeHeight + (readable > 0 ? TextHeightDots : 0);
        int verticalOffset = Math.Max(0, (slotHeightDots - contentHeight) / 2);

        int y = rowTopDots + verticalOffset;

        return $"BARCODE {x},{y},\"128\",{s.BarcodeHeight},{readable},0,{NarrowBar},{NarrowBar * 2},\"{Esc(data)}\"";
    }

    // ──────────────────────────────────────────────────────
    // Single25x50 — 2.5×5 سم: اسم + باركود + رقم
    // ──────────────────────────────────────────────────────
    //
    // أبعاد الوسيلة الإعلامية: 25×50 مم = 200×400 نقطة
    // التوزيع الرأسي (محاذاة للوسط):
    //   1. اسم المنتج — نص مركّز، خط تكيفي، ارتفاع ≈ nameH
    //   2. فراغ (8 نقطة)
    //   3. باركود Code128 — ارتفاع barcodeH = 120 نقطة
    //   4. رقم الباركود — تلقائي (readable=2) ≈ 16 نقطة
    //   5. فراغ سفلي (8 نقطة) — جزء من التمركز العام
    // ──────────────────────────────────────────────────────

    // أبعاد مقاس 25×50
    private const int W25x50 = 200;   // عرض اللابل بالنقط (25 مم × 8)
    private const int H25x50 = 400;   // ارتفاع اللابل بالنقط (50 مم × 8)
    private const int BarcodeH25x50 = 120; // ارتفاع الباركود بالنقط
    private const int HriH = 16;      // ارتفاع الرقم المقروء (human readable)
    private const int GapBetween = 8; // فراغ بين العناصر

    private static void BuildSingle25x50Batch(StringBuilder sb,
        List<BarcodeRow> rows, LabelSettings s)
    {
        int readable = s.PrintHumanReadable ? 2 : 0;

        foreach (var row in rows)
        {
            AppendHeader25x50(sb, s);
            sb.AppendLine("CLS");

            bool hasName = !string.IsNullOrWhiteSpace(row.Name);
            int nameH    = hasName ? NameFontHeight(row.Name.Length, W25x50) : 0;

            // ── حساب موضع البداية (توسيط رأسي) ──────────────
            int hriPart     = readable > 0 ? HriH : 0;
            int totalContent = (hasName ? nameH + GapBetween : 0)
                               + BarcodeH25x50 + hriPart;
            int yStart = Math.Max(8, (H25x50 - totalContent) / 2);

            int curY = yStart;

            // ── 1. الاسم ──────────────────────────────────────
            if (hasName)
            {
                sb.AppendLine(NameTextCmd(row.Name, W25x50 / 2, curY, W25x50));
                curY += nameH + GapBetween;
            }

            // ── 2. الباركود ───────────────────────────────────
            int barcodeX = CalcBarcodeX(row.Barcode, W25x50, 2);
            sb.AppendLine($"BARCODE {barcodeX},{curY},\"128\",{BarcodeH25x50},{readable},0,2,4,\"{Esc(row.Barcode)}\"");

            sb.AppendLine($"PRINT {row.Quantity},1");
            sb.AppendLine();
        }
    }

    // ──────────────────────────────────────────────────────
    // Split25x38 — لابلان جنباً لبعض (25×38 مم كل منهما)
    // ──────────────────────────────────────────────────────
    //
    // أبعاد الوسيلة الإعلامية: 50×38 مم = 400×304 نقطة
    // الخانة اليسرى : X = 0..199    (25 مم = 200 نقطة)
    // الخانة اليمنى : X = 200..399  (25 مم = 200 نقطة)
    //
    // محتوى كل خانة (200×304 نقطة):
    //   1. اسم المنتج — نص مركّز، خط تكيفي
    //   2. باركود Code128 — مركّز أفقياً، ارتفاع barcodeH = 80 نقطة
    //   3. رقم الباركود — تلقائي (readable=2)
    //
    // التوزيع الرأسي: محاذاة للوسط بناءً على الارتفاع الكلي
    // ──────────────────────────────────────────────────────

    private const int W_Split   = 200; // عرض كل خانة (25 مم × 8)
    private const int H_Split   = 304; // ارتفاع كل خانة (38 مم × 8)
    private const int BarcodeH_Split = 80; // ارتفاع الباركود في الـ Split mode

    private static void BuildSplit25x38Batch(StringBuilder sb,
        List<BarcodeRow> rows, LabelSettings s)
    {
        // تزاوج الصفوف: كل لابل فيها صفان جنباً لبعض
        var queue = new Queue<BarcodeRow>(rows);

        // لو العدد فردي → أضف placeholder فارغ في النهاية
        if (queue.Count % 2 != 0)
            queue.Enqueue(new BarcodeRow { Barcode = string.Empty, IsValid = true });

        int readable = s.PrintHumanReadable ? 2 : 0;

        while (queue.Count > 0)
        {
            var left  = queue.Dequeue();
            var right = queue.Dequeue();

            AppendHeader25x38Split(sb, s);
            sb.AppendLine("CLS");

            // ── الخانة اليسرى (xOffset = 0) ──────────────────
            AppendSlotContent(sb, left,  xOffset: 0,       s, readable);

            // ── الخانة اليمنى (xOffset = 200) ────────────────
            AppendSlotContent(sb, right, xOffset: W_Split, s, readable);

            sb.AppendLine("PRINT 1,1");
            sb.AppendLine();
        }
    }

    /// <summary>
    /// يبني أوامر TSPL لمحتوى خانة واحدة في مقاس Split25x38.
    /// </summary>
    private static void AppendSlotContent(StringBuilder sb, BarcodeRow row,
        int xOffset, LabelSettings s, int readable)
    {
        if (string.IsNullOrWhiteSpace(row.Barcode))
            return; // خانة فارغة — CLS وحده يكفي

        bool hasName = !string.IsNullOrWhiteSpace(row.Name);
        int  nameH   = hasName ? NameFontHeight(row.Name.Length, W_Split) : 0;

        int hriPart      = readable > 0 ? HriH : 0;
        int totalContent = (hasName ? nameH + GapBetween : 0)
                           + BarcodeH_Split + hriPart;
        int yStart = Math.Max(8, (H_Split - totalContent) / 2);

        int curY = yStart;

        // ── الاسم ─────────────────────────────────────────────
        if (hasName)
        {
            // مركز X الخانة = xOffset + نصف عرض الخانة
            int cx = xOffset + W_Split / 2;
            sb.AppendLine(NameTextCmd(row.Name, cx, curY, W_Split));
            curY += nameH + GapBetween;
        }

        // ── الباركود ──────────────────────────────────────────
        // X الباركود = xOffset + توسيط داخل الخانة
        int barcodeLocalX = CalcBarcodeXLocal(row.Barcode, W_Split, out int usedNarrow);
        int barcodeAbsX   = xOffset + barcodeLocalX;
        sb.AppendLine($"BARCODE {barcodeAbsX},{curY},\"128\",{BarcodeH_Split},{readable},0,{usedNarrow},{usedNarrow * 2},\"{Esc(row.Barcode)}\"");
    }

    // ──────────────────────────────────────────────────────
    // مساعدون للنص (اسم المنتج)
    // ──────────────────────────────────────────────────────

    /// <summary>
    /// يُنشئ أمر TEXT لاسم المنتج مع اختيار خط وحجم تكيفي.
    /// يستخدم خط Monotype "0" الذي يدعم Unicode (UTF-8 + عربي + لاتيني).
    /// alignment=2 = تمركز حول centerX.
    /// </summary>
    private static string NameTextCmd(string name, int centerX, int y, int slotWidthDots)
    {
        // ── تحديد مضاعفات الخط بناءً على الطول ─────────────
        // الخط "0" (Monotype): عرض الحرف ≈ 8 نقطة × xMul
        // ارتفاع الحرف ≈ 10 نقطة × yMul
        int len         = Math.Max(1, name.Length);
        int available   = slotWidthDots - 10; // هامش 5 نقطة من كل جانب

        int xMul = Math.Max(1, Math.Min(4, available / (len * 8)));
        int yMul = Math.Max(1, Math.Min(5, xMul + 1));

        // alignment=2 → توسيط حول centerX
        return $"TEXT {centerX},{y},\"0\",0,{xMul},{yMul},2,\"{Esc(name)}\"";
    }

    /// <summary>
    /// ارتفاع النص التقريبي (نقطة) بناءً على yMul المحسوب.
    /// </summary>
    private static int NameFontHeight(int nameLen, int slotWidthDots)
    {
        int len       = Math.Max(1, nameLen);
        int available = slotWidthDots - 10;
        int xMul      = Math.Max(1, Math.Min(4, available / (len * 8)));
        int yMul      = Math.Max(1, Math.Min(5, xMul + 1));
        return yMul * 10; // ≈ 10 نقطة × yMul
    }

    // ──────────────────────────────────────────────────────
    // مساعدون للباركود
    // ──────────────────────────────────────────────────────

    /// <summary>
    /// يحسب X البداية للباركود في لابل 25×50 مم (200 نقطة عرض).
    /// يحاول narrowBar=2؛ إذا تجاوز عرض اللابل ينزل إلى narrowBar=1.
    /// </summary>
    private static int CalcBarcodeX(string data, int labelWidthDots, int preferNarrow = 2)
    {
        int modules = 11 * (data.Length + 3) + 2;
        int margin  = 8;

        int narrow  = preferNarrow;
        int bw      = modules * narrow;
        if (bw > labelWidthDots - margin)
        {
            narrow = 1;
            bw     = modules * narrow;
        }
        bw = Math.Min(bw, labelWidthDots - margin);

        return Math.Max(4, (labelWidthDots - bw) / 2);
    }

    /// <summary>
    /// يحسب X البداية للباركود داخل خانة بعرض slotWidth (نسبي).
    /// يُعيد أيضاً narrowBar المستخدم عبر out parameter.
    /// </summary>
    private static int CalcBarcodeXLocal(string data, int slotWidthDots, out int narrow)
    {
        int modules = 11 * (data.Length + 3) + 2;
        int margin  = 8;

        narrow = 2;
        int bw = modules * narrow;
        if (bw > slotWidthDots - margin)
        {
            narrow = 1;
            bw     = modules * narrow;
        }
        bw = Math.Min(bw, slotWidthDots - margin);

        return Math.Max(4, (slotWidthDots - bw) / 2);
    }

    // ──────────────────────────────────────────────────────
    // Headers
    // ──────────────────────────────────────────────────────

    /// <summary>Header للـ Classic mode — كما هو بدون تغيير.</summary>
    private static void AppendHeaderClassic(StringBuilder sb, LabelSettings s)
    {
        sb.AppendLine($"SIZE {s.LabelWidthMm} mm,{s.LabelHeightMm} mm");
        sb.AppendLine($"GAP {s.GapMm} mm,0 mm");
        sb.AppendLine($"DIRECTION {s.Direction}");
        sb.AppendLine($"SPEED {s.Speed}");
        sb.AppendLine($"DENSITY {s.Darkness}");
    }

    /// <summary>
    /// Header للـ Single25x50 mode.
    /// SIZE ثابت: 25 مم × 50 مم.
    /// يتضمن CODEPAGE utf-8 لدعم العربية.
    /// </summary>
    private static void AppendHeader25x50(StringBuilder sb, LabelSettings s)
    {
        sb.AppendLine("SIZE 25 mm,50 mm");
        sb.AppendLine($"GAP {s.GapMm} mm,0 mm");
        sb.AppendLine($"DIRECTION {s.Direction}");
        sb.AppendLine($"SPEED {s.Speed}");
        sb.AppendLine($"DENSITY {s.Darkness}");
        sb.AppendLine("CODEPAGE utf-8");
    }

    /// <summary>
    /// Header للـ Split25x38 mode.
    /// SIZE ثابت: 50 مم × 38 مم (خانتان 25×38 جنباً لبعض).
    /// يتضمن CODEPAGE utf-8 لدعم العربية.
    /// </summary>
    private static void AppendHeader25x38Split(StringBuilder sb, LabelSettings s)
    {
        sb.AppendLine("SIZE 50 mm,38 mm");
        sb.AppendLine($"GAP {s.GapMm} mm,0 mm");
        sb.AppendLine($"DIRECTION {s.Direction}");
        sb.AppendLine($"SPEED {s.Speed}");
        sb.AppendLine($"DENSITY {s.Darkness}");
        sb.AppendLine("CODEPAGE utf-8");
    }

    // ──────────────────────────────────────────────────────
    // Utilities
    // ──────────────────────────────────────────────────────

    private static string Esc(string v) => v.Replace("\"", "\\\"");
    public static int MmToDots(int mm) => mm * DotsPerMm;

    // ── Backward-compat alias ──────────────────────────────
    /// <summary>
    /// يحافظ على التوافق مع AppendHeader القديم.
    /// يستخدم Classic header.
    /// </summary>
    private static void AppendHeader(StringBuilder sb, LabelSettings s)
        => AppendHeaderClassic(sb, s);
}
