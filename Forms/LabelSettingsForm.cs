// ============================================================
// Forms/LabelSettingsForm.cs
// ============================================================
using BarcodePrinter.Models;

namespace BarcodePrinter;

public class LabelSettingsForm : Form
{
    public LabelSettings Result { get; private set; }

    private CheckBox      chkDoubleRow     = null!;
    private NumericUpDown numWidth         = null!;
    private NumericUpDown numHeight        = null!;
    private NumericUpDown numGap           = null!;
    private NumericUpDown numMarginY       = null!;
    private NumericUpDown numBarcodeH      = null!;
    private CheckBox      chkHumanReadable = null!;
    private NumericUpDown numSpeed         = null!;
    private NumericUpDown numDarkness      = null!;
    private NumericUpDown numDirection     = null!;
    private Panel         pnlPreview       = null!;

    public LabelSettingsForm(LabelSettings current)
    {
        Result = current;
        BuildUI(current);
    }

    private void BuildUI(LabelSettings s)
    {
        this.Text            = "إعدادات اللابل والطابعة";
        this.Size            = new Size(500, 640);
        this.FormBorderStyle = FormBorderStyle.FixedDialog;
        this.MaximizeBox     = false;
        this.MinimizeBox     = false;
        this.StartPosition   = FormStartPosition.CenterParent;
        this.Font            = new Font("Segoe UI", 9.5f);
        this.BackColor       = Color.FromArgb(245, 247, 252);

        // ── scroll area ──────────────────────────────────────
        var scroll = new Panel
        {
            Dock       = DockStyle.Fill,
            AutoScroll = true,
            Padding    = new Padding(14, 10, 14, 0)
        };
        this.Controls.Add(scroll);

        int y = 10;

        // helpers
        void SectionLabel(string text)
        {
            scroll.Controls.Add(new Label
            {
                Text      = "  " + text,
                Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 64, 148),
                BackColor = Color.FromArgb(225, 232, 252),
                Location  = new Point(0, y),
                Size      = new Size(456, 24)
            });
            y += 30;
        }

        NumericUpDown AddNum(string label, int val, int min, int max, string unit = "")
        {
            scroll.Controls.Add(new Label
            {
                Text     = label + (unit != "" ? $"  ({unit})" : ""),
                Location = new Point(4, y + 3),
                Size     = new Size(260, 20),
                ForeColor= Color.FromArgb(50, 55, 80)
            });
            var num = new NumericUpDown
            {
                Minimum  = min, Maximum = max,
                Value    = Math.Clamp(val, min, max),
                Location = new Point(268, y),
                Size     = new Size(80, 24),
                Font     = new Font("Segoe UI", 9.5f)
            };
            scroll.Controls.Add(num);
            y += 32;
            return num;
        }

        CheckBox AddCheck(string label, bool val)
        {
            var c = new CheckBox
            {
                Text = label, Checked = val,
                Location = new Point(4, y), Size = new Size(450, 24)
            };
            scroll.Controls.Add(c);
            y += 30;
            return c;
        }

        // ════════════════════════════════════════════════════
        // 1. معاينة شكل اللابل
        // ════════════════════════════════════════════════════
        SectionLabel("📋  شكل اللابل — معاينة");

        pnlPreview = new Panel
        {
            Location  = new Point(4, y),
            Size      = new Size(450, 120),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        pnlPreview.Paint += DrawPreview;
        scroll.Controls.Add(pnlPreview);
        y += 128;

        chkDoubleRow = AddCheck("خانتان فوق بعض في نفس اللابل (8×2 سم → كل خانة 8×1 سم)", s.DoubleRow);
        chkDoubleRow.CheckedChanged += (_, _) => pnlPreview.Invalidate();

        y += 4;

        // ════════════════════════════════════════════════════
        // 2. أبعاد اللابل
        // ════════════════════════════════════════════════════
        SectionLabel("📐  أبعاد اللابل الكاملة");

        numWidth  = AddNum("العرض الكلي",              s.LabelWidthMm,  20, 200, "مم");
        numHeight = AddNum("الارتفاع الكلي",           s.LabelHeightMm, 10, 200, "مم");
        numGap    = AddNum("Gap بين اللابلات",         s.GapMm,          0, 20,  "مم");

        // ════════════════════════════════════════════════════
        // 3. الباركود
        // ════════════════════════════════════════════════════
        SectionLabel("🔲  الباركود");

        numMarginY  = AddNum("هامش رأسي Y من أعلى الخانة",  s.MarginY,      0, 60, "نقطة");
        numBarcodeH = AddNum("ارتفاع الباركود",              s.BarcodeHeight,10, 200,"نقطة");
        chkHumanReadable = AddCheck("طباعة الرقم تحت الباركود ✓", s.PrintHumanReadable);

        // ════════════════════════════════════════════════════
        // 4. الطابعة
        // ════════════════════════════════════════════════════
        SectionLabel("⚙  الطابعة");

        numSpeed     = AddNum("السرعة (1 بطيء — 4 سريع)", s.Speed,    1, 4);
        numDarkness  = AddNum("الداكنية / الحرارة (0–15)", s.Darkness, 0, 15);
        numDirection = AddNum("اتجاه الطباعة (0 أو 1)",   s.Direction,0, 1);

        // ════════════════════════════════════════════════════
        // أزرار
        // ════════════════════════════════════════════════════
        var pnlBtn = new Panel
        {
            Dock = DockStyle.Bottom, Height = 52,
            BackColor = Color.FromArgb(232, 236, 250)
        };
        this.Controls.Add(pnlBtn);

        var btnSave = new Button
        {
            Text = "💾  حفظ الإعدادات", DialogResult = DialogResult.OK,
            Location = new Point(12, 10), Size = new Size(170, 32),
            BackColor = Color.FromArgb(0, 112, 204), ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };
        btnSave.FlatAppearance.BorderSize = 0;
        btnSave.Click += (_, _) => Collect();
        pnlBtn.Controls.Add(btnSave);

        var btnCancel = new Button
        {
            Text = "إلغاء", DialogResult = DialogResult.Cancel,
            Location = new Point(192, 10), Size = new Size(90, 32), FlatStyle = FlatStyle.Flat
        };
        pnlBtn.Controls.Add(btnCancel);

        this.AcceptButton = btnSave;
        this.CancelButton = btnCancel;
    }

    // ──────────────────────────────────────────────────────
    // رسم معاينة شكل اللابل
    // ──────────────────────────────────────────────────────
    private void DrawPreview(object? sender, PaintEventArgs e)
    {
        var g   = e.Graphics;
        var w   = pnlPreview.Width  - 2;
        var h   = pnlPreview.Height - 2;

        g.Clear(Color.White);

        bool dbl = chkDoubleRow?.Checked ?? true;

        // رسم اللابل الكبيرة
        using var borderPen = new Pen(Color.FromArgb(60, 90, 180), 2);
        using var midPen    = new Pen(Color.FromArgb(160, 180, 220), 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        using var bcBrush   = new SolidBrush(Color.FromArgb(30, 30, 80));
        using var dimFont   = new Font("Segoe UI", 7f);
        using var lblFont   = new Font("Segoe UI", 7.5f, FontStyle.Bold);

        int pad = 12;
        int lx = pad, ly = 20, lw = w - pad * 2, lh = h - 30;

        // خلفية اللابل
        g.FillRectangle(new SolidBrush(Color.FromArgb(250, 252, 255)), lx, ly, lw, lh);
        g.DrawRectangle(borderPen, lx, ly, lw, lh);

        if (dbl)
        {
            // خط الفصل في المنتصف
            int midY = ly + lh / 2;
            g.DrawLine(midPen, lx + 4, midY, lx + lw - 4, midY);

            // الخانة العليا — باركود وهمي
            DrawFakeBarcode(g, bcBrush, lx + 8, ly + 6, lw - 16, lh / 2 - 14);
            g.DrawString("1234567890", dimFont, Brushes.DimGray, lx + lw / 2 - 25, ly + lh / 2 - 12);

            // الخانة السفلى — باركود وهمي
            DrawFakeBarcode(g, bcBrush, lx + 8, midY + 6, lw - 16, lh / 2 - 14);
            g.DrawString("0987654321", dimFont, Brushes.DimGray, lx + lw / 2 - 25, ly + lh - 12);

            // تسميات
            g.DrawString("خانة علوية (4×1 سم)", lblFont, Brushes.Gray, lx + 4, ly + 2);
            g.DrawString("خانة سفلى (4×1 سم)",  lblFont, Brushes.Gray, lx + 4, midY + 2);
        }
        else
        {
            DrawFakeBarcode(g, bcBrush, lx + 8, ly + 10, lw - 16, lh - 24);
            g.DrawString("1234567890", dimFont, Brushes.DimGray, lx + lw / 2 - 25, ly + lh - 14);
            g.DrawString("خانة واحدة (8×2 سم)", lblFont, Brushes.Gray, lx + 4, ly + 2);
        }

        // قياسات
        g.DrawString("← 8 سم →", dimFont, Brushes.SlateGray, lx + lw / 2 - 20, ly + lh + 4);
    }

    private static void DrawFakeBarcode(Graphics g, SolidBrush brush,
        int x, int y, int w, int h)
    {
        // باركود وهمي بأشكال خطوط عشوائية
        var rnd = new Random(42);
        int bx  = x + 4;
        int bw  = w - 8;
        int bh  = h - 2;
        for (int i = 0; i < bw; i += rnd.Next(1, 4))
        {
            int barW = rnd.Next(1, 3);
            if (rnd.Next(2) == 0)
                g.FillRectangle(brush, bx + i, y + 2, barW, bh - 4);
        }
    }

    // ──────────────────────────────────────────────────────
    private void Collect()
    {
        Result = new LabelSettings
        {
            DoubleRow         = chkDoubleRow.Checked,
            LabelWidthMm      = (int)numWidth.Value,
            LabelHeightMm     = (int)numHeight.Value,
            GapMm             = (int)numGap.Value,
            MarginY           = (int)numMarginY.Value,
            BarcodeHeight     = (int)numBarcodeH.Value,
            PrintHumanReadable= chkHumanReadable.Checked,
            Speed             = (int)numSpeed.Value,
            Darkness          = (int)numDarkness.Value,
            Direction         = (int)numDirection.Value,
        };
    }
}
