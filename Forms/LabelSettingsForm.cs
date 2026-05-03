// ============================================================
// Forms/LabelSettingsForm.cs
// ============================================================
using BarcodePrinter.Models;

namespace BarcodePrinter;

public class LabelSettingsForm : Form
{
    public LabelSettings Result { get; private set; }

    private ComboBox      cboSizeMode      = null!;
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
    private Panel         pnlClassicOptions = null!;

    public LabelSettingsForm(LabelSettings current)
    {
        Result = current;
        BuildUI(current);
    }

    private void BuildUI(LabelSettings s)
    {
        this.Text            = "إعدادات اللابل والطابعة";
        this.Size            = new Size(500, 720);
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
        // 1. مقاس اللابل — اختيار الوضع
        // ════════════════════════════════════════════════════
        SectionLabel("📐  مقاس اللابل");

        scroll.Controls.Add(new Label
        {
            Text     = "وضع الطباعة:",
            Location = new Point(4, y + 3),
            Size     = new Size(260, 20),
            ForeColor= Color.FromArgb(50, 55, 80)
        });
        cboSizeMode = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location      = new Point(268, y),
            Size          = new Size(180, 24),
            Font          = new Font("Segoe UI", 9.5f)
        };
        cboSizeMode.Items.AddRange(new object[]
        {
            "Classic (80×20 مم — النمط الأصلي)",
            "2.5×5 سم — اسم + باركود + رقم",
            "25×38 Split — لابلان جنباً لبعض"
        });
        cboSizeMode.SelectedIndex = (int)s.SizeMode;
        scroll.Controls.Add(cboSizeMode);
        y += 38;

        // ── وصف المقاس المختار ──────────────────────────────
        var lblSizeInfo = new Label
        {
            Text      = GetSizeModeDescription(s.SizeMode),
            Location  = new Point(4, y),
            Size      = new Size(450, 36),
            ForeColor = Color.FromArgb(80, 100, 80),
            Font      = new Font("Segoe UI", 8.5f),
            BackColor = Color.FromArgb(230, 245, 230)
        };
        scroll.Controls.Add(lblSizeInfo);
        y += 44;

        cboSizeMode.SelectedIndexChanged += (_, _) =>
        {
            lblSizeInfo.Text = GetSizeModeDescription((LabelSizeMode)cboSizeMode.SelectedIndex);
            pnlClassicOptions.Visible = (cboSizeMode.SelectedIndex == 0);
            pnlPreview.Invalidate();
        };

        // ════════════════════════════════════════════════════
        // 2. معاينة شكل اللابل
        // ════════════════════════════════════════════════════
        SectionLabel("📋  شكل اللابل — معاينة");

        pnlPreview = new Panel
        {
            Location    = new Point(4, y),
            Size        = new Size(450, 130),
            BackColor   = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };
        pnlPreview.Paint += DrawPreview;
        scroll.Controls.Add(pnlPreview);
        y += 138;

        // ════════════════════════════════════════════════════
        // 3. خيارات Classic Mode (مخفية للمقاسات الجديدة)
        // ════════════════════════════════════════════════════
        pnlClassicOptions = new Panel
        {
            Location  = new Point(0, y),
            Size      = new Size(456, 300),
            Visible   = (s.SizeMode == LabelSizeMode.Classic)
        };
        scroll.Controls.Add(pnlClassicOptions);

        int cy = 0;

        void ClassicSectionLabel(string text)
        {
            pnlClassicOptions.Controls.Add(new Label
            {
                Text      = "  " + text,
                Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = Color.FromArgb(22, 64, 148),
                BackColor = Color.FromArgb(225, 232, 252),
                Location  = new Point(0, cy),
                Size      = new Size(456, 24)
            });
            cy += 30;
        }

        NumericUpDown ClassicAddNum(string label, int val, int min, int max, string unit = "")
        {
            pnlClassicOptions.Controls.Add(new Label
            {
                Text     = label + (unit != "" ? $"  ({unit})" : ""),
                Location = new Point(4, cy + 3),
                Size     = new Size(260, 20),
                ForeColor= Color.FromArgb(50, 55, 80)
            });
            var num = new NumericUpDown
            {
                Minimum  = min, Maximum = max,
                Value    = Math.Clamp(val, min, max),
                Location = new Point(268, cy),
                Size     = new Size(80, 24),
                Font     = new Font("Segoe UI", 9.5f)
            };
            pnlClassicOptions.Controls.Add(num);
            cy += 32;
            return num;
        }

        CheckBox ClassicAddCheck(string label, bool val)
        {
            var c = new CheckBox
            {
                Text = label, Checked = val,
                Location = new Point(4, cy), Size = new Size(450, 24)
            };
            pnlClassicOptions.Controls.Add(c);
            cy += 30;
            return c;
        }

        ClassicSectionLabel("📐  أبعاد اللابل (Classic)");
        chkDoubleRow = ClassicAddCheck("خانتان فوق بعض في نفس اللابل (8×2 سم → كل خانة 8×1 سم)", s.DoubleRow);
        chkDoubleRow.CheckedChanged += (_, _) => pnlPreview.Invalidate();

        numWidth  = ClassicAddNum("العرض الكلي",      s.LabelWidthMm,  20, 200, "مم");
        numHeight = ClassicAddNum("الارتفاع الكلي",   s.LabelHeightMm, 10, 200, "مم");
        numGap    = ClassicAddNum("Gap بين اللابلات", s.GapMm,          0, 20,  "مم");

        ClassicSectionLabel("🔲  الباركود (Classic)");
        numMarginY  = ClassicAddNum("هامش رأسي Y من أعلى الخانة", s.MarginY,      0, 60, "نقطة");
        numBarcodeH = ClassicAddNum("ارتفاع الباركود",             s.BarcodeHeight,10, 200,"نقطة");
        chkHumanReadable = ClassicAddCheck("طباعة الرقم تحت الباركود ✓", s.PrintHumanReadable);

        y += cy + 8;

        // ════════════════════════════════════════════════════
        // 4. الطابعة (مشتركة لجميع الأوضاع)
        // ════════════════════════════════════════════════════
        SectionLabel("⚙  الطابعة");

        numSpeed     = AddNum("السرعة (1 بطيء — 4 سريع)", s.Speed,    1, 4);
        numDarkness  = AddNum("الداكنية / الحرارة (0–15)", s.Darkness, 0, 15);
        numDirection = AddNum("اتجاه الطباعة (0 أو 1)",   s.Direction,0, 1);

        if (s.SizeMode != LabelSizeMode.Classic)
        {
            // For non-classic, we still need Gap and HumanReadable
            numGap           = AddNum("Gap بين اللابلات", s.GapMm, 0, 20, "مم");
            chkHumanReadable = AddCheck("طباعة الرقم تحت الباركود ✓", s.PrintHumanReadable);
        }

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

    private static string GetSizeModeDescription(LabelSizeMode mode) => mode switch
    {
        LabelSizeMode.Single25x50 =>
            "✅ 25×50 مم — لابل واحد: اسم + باركود + رقم باركود\n" +
            "📄 إكسل: عمود A = الاسم، عمود B = الباركود، عمود C = الكمية",
        LabelSizeMode.Split25x38 =>
            "✅ 25×38 مم × لابلان جنباً لبعض (إجمالي 50×38 مم)\n" +
            "📄 إكسل: عمود A = الاسم، عمود B = الباركود، عمود C = الكمية",
        _ =>
            "✅ النمط الأصلي — 80×20 مم، خانة واحدة أو خانتان فوق بعض\n" +
            "📄 إكسل: عمود A = الباركود، عمود B = الكمية"
    };

    // ──────────────────────────────────────────────────────
    // رسم معاينة شكل اللابل
    // ──────────────────────────────────────────────────────
    private void DrawPreview(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

        var mode = (LabelSizeMode)(cboSizeMode?.SelectedIndex ?? 0);

        switch (mode)
        {
            case LabelSizeMode.Single25x50:
                DrawPreview25x50(g);
                break;
            case LabelSizeMode.Split25x38:
                DrawPreviewSplit25x38(g);
                break;
            default:
                DrawPreviewClassic(g);
                break;
        }
    }

    private void DrawPreviewClassic(Graphics g)
    {
        var w = pnlPreview.Width  - 2;
        var h = pnlPreview.Height - 2;
        g.Clear(Color.White);

        bool dbl = chkDoubleRow?.Checked ?? true;

        using var borderPen = new Pen(Color.FromArgb(60, 90, 180), 2);
        using var midPen    = new Pen(Color.FromArgb(160, 180, 220), 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        using var bcBrush   = new SolidBrush(Color.FromArgb(30, 30, 80));
        using var dimFont   = new Font("Segoe UI", 7f);
        using var lblFont   = new Font("Segoe UI", 7.5f, FontStyle.Bold);

        int pad = 12;
        int lx = pad, ly = 20, lw = w - pad * 2, lh = h - 30;

        g.FillRectangle(new SolidBrush(Color.FromArgb(250, 252, 255)), lx, ly, lw, lh);
        g.DrawRectangle(borderPen, lx, ly, lw, lh);

        if (dbl)
        {
            int midY = ly + lh / 2;
            g.DrawLine(midPen, lx + 4, midY, lx + lw - 4, midY);
            DrawFakeBarcode(g, bcBrush, lx + 8, ly + 6, lw - 16, lh / 2 - 14);
            g.DrawString("1234567890", dimFont, Brushes.DimGray, lx + lw / 2 - 25, ly + lh / 2 - 12);
            DrawFakeBarcode(g, bcBrush, lx + 8, midY + 6, lw - 16, lh / 2 - 14);
            g.DrawString("0987654321", dimFont, Brushes.DimGray, lx + lw / 2 - 25, ly + lh - 12);
            g.DrawString("خانة علوية (4×1 سم)", lblFont, Brushes.Gray, lx + 4, ly + 2);
            g.DrawString("خانة سفلى (4×1 سم)",  lblFont, Brushes.Gray, lx + 4, midY + 2);
        }
        else
        {
            DrawFakeBarcode(g, bcBrush, lx + 8, ly + 10, lw - 16, lh - 24);
            g.DrawString("1234567890", dimFont, Brushes.DimGray, lx + lw / 2 - 25, ly + lh - 14);
            g.DrawString("خانة واحدة (8×2 سم)", lblFont, Brushes.Gray, lx + 4, ly + 2);
        }

        g.DrawString("← 8 سم →", dimFont, Brushes.SlateGray, lx + lw / 2 - 20, ly + lh + 4);
    }

    private void DrawPreview25x50(Graphics g)
    {
        var w = pnlPreview.Width  - 2;
        var h = pnlPreview.Height - 2;
        g.Clear(Color.White);

        using var borderPen = new Pen(Color.FromArgb(30, 140, 80), 2);
        using var bcBrush   = new SolidBrush(Color.FromArgb(30, 30, 80));
        using var dimFont   = new Font("Segoe UI", 7f);
        using var lblFont   = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        using var nameBrush = new SolidBrush(Color.FromArgb(30, 80, 160));

        // مقاس 25×50 → نسبة العرض للارتفاع = 1:2
        // نرسمه في المنتصف بنسبة صحيحة
        int lw = Math.Min(w - 60, (h - 30) / 2);
        int lh = lw * 2;
        int lx = (w - lw) / 2;
        int ly = (h - lh) / 2 + 10;

        g.FillRectangle(new SolidBrush(Color.FromArgb(248, 255, 250)), lx, ly, lw, lh);
        g.DrawRectangle(borderPen, lx, ly, lw, lh);

        // اسم
        int nameY = ly + 6;
        g.FillRectangle(new SolidBrush(Color.FromArgb(200, 220, 255)), lx + 4, nameY, lw - 8, 12);
        g.DrawString("اسم المنتج", dimFont, nameBrush, lx + lw/2 - 18, nameY + 1);

        // باركود
        int bcY = nameY + 18;
        int bcH = lh / 2 - 10;
        DrawFakeBarcode(g, bcBrush, lx + 4, bcY, lw - 8, bcH);

        // رقم الباركود
        g.DrawString("1234567890", dimFont, Brushes.DimGray, lx + lw/2 - 22, bcY + bcH + 2);

        // تسميات
        g.DrawString("2.5 سم", dimFont, Brushes.SlateGray, lx + lw + 2, ly + lh / 2 - 6);
        g.DrawString("← 2.5 سم →", dimFont, Brushes.SlateGray, lx + lw/2 - 18, ly + lh + 4);
        g.DrawString("5 سم", dimFont, Brushes.SlateGray, lx - 22, ly + lh / 2 - 6);
    }

    private void DrawPreviewSplit25x38(Graphics g)
    {
        var w = pnlPreview.Width  - 2;
        var h = pnlPreview.Height - 2;
        g.Clear(Color.White);

        using var borderPen = new Pen(Color.FromArgb(140, 80, 20), 2);
        using var splitPen  = new Pen(Color.FromArgb(200, 150, 80), 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash };
        using var bcBrush   = new SolidBrush(Color.FromArgb(30, 30, 80));
        using var dimFont   = new Font("Segoe UI", 7f);
        using var lblFont   = new Font("Segoe UI", 7.5f, FontStyle.Bold);
        using var nameBrush = new SolidBrush(Color.FromArgb(30, 80, 160));

        // إجمالي 50×38 مم → نسبة العرض للارتفاع = 50:38 ≈ 1.32:1
        int totalW = Math.Min(w - 40, (int)((h - 30) * 1.32));
        int totalH = (int)(totalW / 1.32);
        int lx = (w - totalW) / 2;
        int ly = (h - totalH) / 2 + 10;
        int halfW = totalW / 2;

        // خلفية
        g.FillRectangle(new SolidBrush(Color.FromArgb(255, 252, 245)), lx, ly, totalW, totalH);
        g.DrawRectangle(borderPen, lx, ly, totalW, totalH);

        // خط الفصل بين الخانتين
        g.DrawLine(splitPen, lx + halfW, ly + 4, lx + halfW, ly + totalH - 4);

        // ── الخانة اليسرى ──────────────────────────────────
        int pad = 4;
        DrawSlotPreview(g, bcBrush, dimFont, nameBrush,
            lx + pad, ly + pad, halfW - 2 * pad, totalH - 2 * pad, "اسم", "1234567890");

        // ── الخانة اليمنى ──────────────────────────────────
        DrawSlotPreview(g, bcBrush, dimFont, nameBrush,
            lx + halfW + pad, ly + pad, halfW - 2 * pad, totalH - 2 * pad, "اسم", "0987654321");

        // تسميات خارجية
        g.DrawString("← 25 مم →", dimFont, Brushes.SlateGray, lx + halfW/2 - 16, ly + totalH + 2);
        g.DrawString("← 25 مم →", dimFont, Brushes.SlateGray, lx + halfW + halfW/2 - 16, ly + totalH + 2);
        g.DrawString("38 مم", dimFont, Brushes.SlateGray, lx + totalW + 2, ly + totalH / 2 - 6);
    }

    private static void DrawSlotPreview(Graphics g, SolidBrush bcBrush, Font dimFont,
        SolidBrush nameBrush, int x, int y, int w, int h, string nameText, string barcodeNum)
    {
        // اسم
        g.FillRectangle(new SolidBrush(Color.FromArgb(200, 220, 255)), x + 2, y + 2, w - 4, 10);
        g.DrawString(nameText, dimFont, nameBrush, x + w / 2 - 8, y + 2);

        // باركود
        int bcY = y + 16;
        int bcH = (int)(h * 0.45);
        DrawFakeBarcode(g, bcBrush, x + 2, bcY, w - 4, bcH);

        // رقم
        g.DrawString(barcodeNum, dimFont, Brushes.DimGray, x + 2, bcY + bcH + 2);
    }

    private static void DrawFakeBarcode(Graphics g, SolidBrush brush,
        int x, int y, int w, int h)
    {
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
        var mode = (LabelSizeMode)(cboSizeMode?.SelectedIndex ?? 0);

        // للأوضاع الجديدة، بعض خيارات Classic لها قيم افتراضية
        int width    = mode == LabelSizeMode.Classic ? (int)numWidth.Value  : 80;
        int height   = mode == LabelSizeMode.Classic ? (int)numHeight.Value : 20;
        int marginY  = mode == LabelSizeMode.Classic ? (int)numMarginY.Value : 4;
        int barcodeH = mode == LabelSizeMode.Classic ? (int)numBarcodeH.Value : 48;
        bool dbl     = mode == LabelSizeMode.Classic && (chkDoubleRow?.Checked ?? true);

        Result = new LabelSettings
        {
            SizeMode          = mode,
            DoubleRow         = dbl,
            LabelWidthMm      = width,
            LabelHeightMm     = height,
            GapMm             = (int)numGap.Value,
            MarginY           = marginY,
            BarcodeHeight     = barcodeH,
            PrintHumanReadable= chkHumanReadable?.Checked ?? true,
            Speed             = (int)numSpeed.Value,
            Darkness          = (int)numDarkness.Value,
            Direction         = (int)numDirection.Value,
        };
    }
}
