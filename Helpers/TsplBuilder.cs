// ============================================================
// Helpers/TsplBuilder.cs
// ============================================================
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
// لو الكمية فردية → اللابل الأخيرة: خانة علوية فيها الباركود +
//                                    خانة سفلى فاضية (مطبوعة بـ CLS بس)
// ده يضمن إن اللفة مش بتعمل shift.
// ============================================================
using System.Text;
using BarcodePrinter.Models;

namespace BarcodePrinter.Helpers;

public static class TsplBuilder
{
    private const int DotsPerMm = 8;

    // ──────────────────────────────────────────────────────
    // الواجهة الرئيسية
    // ──────────────────────────────────────────────────────

    public static string BuildBatch(IEnumerable<BarcodeRow> rows, LabelSettings s)
    {
        var valid = rows.Where(r => r.IsValid).ToList();
        var sb    = new StringBuilder();

        if (s.DoubleRow)
            BuildDoubleRowBatch(sb, valid, s);
        else
            BuildSingleRowBatch(sb, valid, s);

        Logger.Info($"TSPL batch: {valid.Count} rows, doubleRow={s.DoubleRow}");
        return sb.ToString();
    }

    public static string BuildLabel(BarcodeRow row, LabelSettings s)
    {
        // للاستخدام في single-row mode فقط
        var sb       = new StringBuilder();
        int readable = s.PrintHumanReadable ? 2 : 0;
        AppendHeader(sb, s);
        sb.AppendLine("CLS");
        sb.AppendLine(BarcodeCmd(s, s.TopRowY, row.Barcode, readable));
        sb.AppendLine($"PRINT {row.Quantity},1");
        sb.AppendLine();
        return sb.ToString();
    }

    // ──────────────────────────────────────────────────────
    // Double-Row: اتنين باركود فوق بعض في نفس اللابل
    // ──────────────────────────────────────────────────────

    private static void BuildDoubleRowBatch(StringBuilder sb,
        List<BarcodeRow> rows, LabelSettings s)
    {
        // وسّع كل صف لقائمة باركودات مفردة بعدد الكمية
        var queue = new Queue<string>();
        foreach (var row in rows)
            for (int i = 0; i < row.Quantity; i++)
                queue.Enqueue(row.Barcode);

        // ── لو العدد الكلي فردي → زوّد باركود فاضي في الآخر ──
        // السبب: اللابل الأخيرة لازم تكون فيها خانتين مطبوعتين
        // (حتى لو الثانية فاضية) عشان:
        //   1. الطابعة ما تعملش shift للمنتج الجاي
        //   2. لو فيه منتج تاني بعده، مش هيتطبع في نفس اللابل
        if (queue.Count % 2 != 0)
            queue.Enqueue(string.Empty);  // placeholder — خانة فاضية مقصودة

        int readable = s.PrintHumanReadable ? 2 : 0;

        while (queue.Count > 0)
        {
            string top    = queue.Dequeue();
            string bottom = queue.Dequeue();   // دايماً موجود دلوقتي

            AppendHeader(sb, s);
            sb.AppendLine("CLS");

            // ── الخانة العليا ─────────────────────────────
            if (!string.IsNullOrEmpty(top))
                sb.AppendLine(BarcodeCmd(s, s.TopRowY, top, readable));

            // ── الخانة السفلى ─────────────────────────────
            if (!string.IsNullOrEmpty(bottom))
                sb.AppendLine(BarcodeCmd(s, s.BottomRowY, bottom, readable));
            // لو bottom فاضي: CLS وحده كافي، الخانة تبقى بيضاء

            sb.AppendLine("PRINT 1,1");
            sb.AppendLine();
        }
    }

    // ──────────────────────────────────────────────────────
    // Single-Row
    // ──────────────────────────────────────────────────────

    private static void BuildSingleRowBatch(StringBuilder sb,
        List<BarcodeRow> rows, LabelSettings s)
    {
        int readable = s.PrintHumanReadable ? 2 : 0;
        foreach (var row in rows)
        {
            AppendHeader(sb, s);
            sb.AppendLine("CLS");
            sb.AppendLine(BarcodeCmd(s, s.TopRowY, row.Barcode, readable));
            sb.AppendLine($"PRINT {row.Quantity},1");
            sb.AppendLine();
        }
    }

    // ──────────────────────────────────────────────────────
    // بناء سطر BARCODE مع توسيط أفقي ورأسي حقيقي
    // ──────────────────────────────────────────────────────

    /// <summary>
    /// يبني سطر BARCODE مع توسيط دقيق أفقياً ورأسياً داخل الخانة.
    ///
    /// التوسيط الأفقي — حساب عرض Code128 بدقة:
    ///   Code128: Start(11) + data(n×11) + checksum(11) + Stop(13) = 11*(n+3)+2 module
    ///   narrow bar = 2 dots  →  barcodeWidth = modules * 2
    ///   X = (labelWidthDots - barcodeWidthDots) / 2
    ///
    /// التوسيط الرأسي:
    ///   slotHeight = (LabelHeightMm/2) * 8   (كل خانة = نص اللابل)
    ///   Y = rowTopDots + (slotHeight - BarcodeHeight - textHeight) / 2
    /// </summary>
    private static string BarcodeCmd(LabelSettings s, int rowTopDots, string data, int readable)
    {
        const int NarrowBar      = 2;   // dots — يطابق المعامل قبل الأخير في BARCODE
        const int TextHeightDots = 16;  // تقدير ارتفاع human-readable text

        // ── عرض اللابل بالنقط ────────────────────────────
        int labelWidthDots = s.LabelWidthMm * DotsPerMm;   // 80×8 = 640

        // ── حساب عرض Code128 بدقة ────────────────────────
        // modules = 11*(n+3)+2  حيث n = عدد حروف البيانات
        int modules          = 11 * (data.Length + 3) + 2;
        int barcodeWidthDots = modules * NarrowBar;

        // لا يتجاوز اللابل مع هامش 8 نقطة من كل جهة
        int maxWidth = labelWidthDots - 16;
        if (barcodeWidthDots > maxWidth)
            barcodeWidthDots = maxWidth;

        // ── X: توسيط أفقي حقيقي ──────────────────────────
        int x = (labelWidthDots - barcodeWidthDots) / 2;
        x = Math.Max(4, x);

        // ── Y: توسيط رأسي داخل الخانة ────────────────────
        int slotHeightDots = (s.LabelHeightMm / 2) * DotsPerMm;  // (20/2)×8 = 80
        int contentHeight  = s.BarcodeHeight + (readable > 0 ? TextHeightDots : 0);
        int verticalOffset = Math.Max(0, (slotHeightDots - contentHeight) / 2);

        int y = rowTopDots + verticalOffset;

        return $"BARCODE {x},{y},\"128\",{s.BarcodeHeight},{readable},0,{NarrowBar},{NarrowBar * 2},\"{Esc(data)}\"";
    }

    // ──────────────────────────────────────────────────────
    // Header مشترك
    // ──────────────────────────────────────────────────────

    private static void AppendHeader(StringBuilder sb, LabelSettings s)
    {
        sb.AppendLine($"SIZE {s.LabelWidthMm} mm,{s.LabelHeightMm} mm");
        sb.AppendLine($"GAP {s.GapMm} mm,0 mm");
        sb.AppendLine($"DIRECTION {s.Direction}");
        sb.AppendLine($"SPEED {s.Speed}");
        sb.AppendLine($"DENSITY {s.Darkness}");
    }

    private static string Esc(string v) => v.Replace("\"", "\\\"");
    public static int MmToDots(int mm) => mm * DotsPerMm;
}
