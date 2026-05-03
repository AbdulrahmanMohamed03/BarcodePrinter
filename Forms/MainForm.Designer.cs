// ============================================================
// Forms/MainForm.Designer.cs — UI layout (code-first, no .resx)
// ============================================================
namespace BarcodePrinter;

partial class MainForm
{
    private System.ComponentModel.IContainer components = null!;

    // ── Controls ─────────────────────────────────────────────
    private Panel        pnlTop      = null!;
    private Panel        pnlBottom   = null!;
    private Panel        pnlPreview  = null!;
    private GroupBox     grpPrinter  = null!;
    private GroupBox     grpFile     = null!;
    private ComboBox     cboPrinter  = null!;
    private Button       btnRefreshPrinters = null!;
    private Button       btnUpload   = null!;
    private Button       btnPrint    = null!;
    private Button       btnCancel   = null!;
    private Button       btnSettings = null!;
    private Label        lblFile     = null!;
    private Label        lblStatus   = null!;
    private Label        lblPrinterCaption  = null!;
    private Label        lblPreviewCaption  = null!;
    private Label        lblPreviewBarcode  = null!;
    private DataGridView grid        = null!;
    private ProgressBar  progressBar = null!;
    private PictureBox   picPreview  = null!;
    private StatusStrip  statusStrip = null!;
    private ToolStripStatusLabel tsslInfo = null!;
    private Panel pnlGridContainer = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
            components.Dispose();
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();

        // ── Form ─────────────────────────────────────────────
        this.Text            = "Barcode Batch Printer — TSC TDP-225";
        this.Size            = new Size(1100, 700);
        this.MinimumSize     = new Size(900, 580);
        this.StartPosition   = FormStartPosition.CenterScreen;
        this.Font            = new Font("Segoe UI", 9.5f);
        this.AllowDrop       = true;
        this.BackColor       = Color.FromArgb(240, 242, 248);

        var tt = new ToolTip();

        // ════════════════════════════════════════════════════
        // TOP HEADER PANEL
        // ════════════════════════════════════════════════════
        pnlTop = new Panel
        {
            Dock      = DockStyle.Top,
            Height    = 130,
            BackColor = Color.FromArgb(22, 64, 148),
        };
        this.Controls.Add(pnlTop);

        // Left: icon + title block
        var lblIcon = new Label
        {
            Text      = "🖨",
            Font      = new Font("Segoe UI Emoji", 26f),
            ForeColor = Color.White,
            AutoSize  = true,
            Location  = new Point(18, 14)
        };
        pnlTop.Controls.Add(lblIcon);

        var lblTitle = new Label
        {
            Text      = "Barcode Batch Printer",
            ForeColor = Color.White,
            Font      = new Font("Segoe UI", 16f, FontStyle.Bold),
            AutoSize  = true,
            Location  = new Point(70, 16)
        };
        pnlTop.Controls.Add(lblTitle);

        var lblSubtitle = new Label
        {
            Text      = "TSC TDP-225  ·  TSPL Direct Print  ·  Upload Excel → Print",
            ForeColor = Color.FromArgb(160, 195, 255),
            Font      = new Font("Segoe UI", 8.5f),
            AutoSize  = true,
            Location  = new Point(72, 48)
        };
        pnlTop.Controls.Add(lblSubtitle);

        // ── Toolbar row inside top panel ─────────────────────
        // Uses a Panel anchored to bottom of pnlTop for clean alignment
        var pnlToolbar = new Panel
        {
            BackColor = Color.FromArgb(15, 50, 125),
            Height    = 52,
            Dock      = DockStyle.Bottom
        };
        pnlTop.Controls.Add(pnlToolbar);

        // Printer label
        var lblPrinterCaption2 = new Label
        {
            Text      = "Printer:",
            ForeColor = Color.FromArgb(180, 210, 255),
            Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
            AutoSize  = true,
            Location  = new Point(14, 16)
        };
        pnlToolbar.Controls.Add(lblPrinterCaption2);

        cboPrinter = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location      = new Point(68, 13),
            Size          = new Size(280, 26),
            Font          = new Font("Segoe UI", 9.5f),
            FlatStyle     = FlatStyle.Flat
        };
        pnlToolbar.Controls.Add(cboPrinter);

        btnRefreshPrinters = MakeToolbarButton("↺", 356, 13, 32, 26);
        btnRefreshPrinters.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        tt.SetToolTip(btnRefreshPrinters, "Refresh printer list");
        btnRefreshPrinters.Click += btnRefreshPrinters_Click;
        pnlToolbar.Controls.Add(btnRefreshPrinters);

        // Vertical separator
        var sep1 = new Panel { BackColor = Color.FromArgb(50, 80, 160), Location = new Point(400, 8), Size = new Size(1, 36) };
        pnlToolbar.Controls.Add(sep1);

        // File label
        var lblFileCaption = new Label
        {
            Text      = "File:",
            ForeColor = Color.FromArgb(180, 210, 255),
            Font      = new Font("Segoe UI", 9f, FontStyle.Bold),
            AutoSize  = true,
            Location  = new Point(412, 16)
        };
        pnlToolbar.Controls.Add(lblFileCaption);

        lblFile = new Label
        {
            Text      = "No file selected — drag & drop .xlsx here or click Upload",
            ForeColor = Color.FromArgb(210, 230, 255),
            Font      = new Font("Segoe UI", 9f),
            AutoSize  = false,
            Location  = new Point(448, 15),
            Size      = new Size(390, 22),
            TextAlign = ContentAlignment.MiddleLeft
        };
        pnlToolbar.Controls.Add(lblFile);

        btnUpload = MakeGreenButton("📂  Upload Excel", 846, 10, 145, 32);
        btnUpload.Font  = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        btnUpload.Click += btnUpload_Click;
        pnlToolbar.Controls.Add(btnUpload);

        // ════════════════════════════════════════════════════
        // BOTTOM ACTION BAR
        // ════════════════════════════════════════════════════
        pnlBottom = new Panel
        {
            Dock      = DockStyle.Bottom,
            Height    = 58,
            BackColor = Color.FromArgb(228, 232, 242),
        };
        // Draw a top border line on the bottom panel via Paint
        pnlBottom.Paint += (s, e) =>
        {
            e.Graphics.DrawLine(new Pen(Color.FromArgb(200, 205, 220), 1), 0, 0, pnlBottom.Width, 0);
        };
        this.Controls.Add(pnlBottom);

        // Print button
        btnPrint = new Button
        {
            Text      = "🖨  PRINT",
            Location  = new Point(12, 12),
            Size      = new Size(140, 34),
            Font      = new Font("Segoe UI", 10.5f, FontStyle.Bold),
            BackColor = Color.FromArgb(0, 112, 204),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor    = Cursors.Hand,
            Enabled   = false
        };
        btnPrint.FlatAppearance.BorderSize  = 0;
        btnPrint.FlatAppearance.MouseOverBackColor = Color.FromArgb(0, 90, 170);
        btnPrint.Click += btnPrint_Click;
        pnlBottom.Controls.Add(btnPrint);

        // Cancel button
        btnCancel = new Button
        {
            Text      = "⏹  Cancel",
            Location  = new Point(162, 12),
            Size      = new Size(110, 34),
            Font      = new Font("Segoe UI", 9.5f),
            BackColor = Color.FromArgb(192, 40, 40),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor    = Cursors.Hand,
            Enabled   = false
        };
        btnCancel.FlatAppearance.BorderSize = 0;
        btnCancel.FlatAppearance.MouseOverBackColor = Color.FromArgb(160, 30, 30);
        btnCancel.Click += btnCancel_Click;
        pnlBottom.Controls.Add(btnCancel);

        // Settings button
        btnSettings = new Button
        {
            Text      = "⚙  Label Size",
            Location  = new Point(284, 12),
            Size      = new Size(120, 34),
            Font      = new Font("Segoe UI", 9.5f),
            BackColor = Color.FromArgb(90, 95, 115),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor    = Cursors.Hand
        };
        btnSettings.FlatAppearance.BorderSize = 0;
        btnSettings.FlatAppearance.MouseOverBackColor = Color.FromArgb(70, 75, 95);
        btnSettings.Click += btnSettings_Click;
        pnlBottom.Controls.Add(btnSettings);

        // Progress bar (hidden until printing)
        progressBar = new ProgressBar
        {
            Location = new Point(420, 18),
            Size     = new Size(380, 18),
            Visible  = false,
            Style    = ProgressBarStyle.Continuous
        };
        pnlBottom.Controls.Add(progressBar);

        // Status label
        lblStatus = new Label
        {
            Text      = "Ready — load an Excel file to begin",
            Location  = new Point(420, 18),
            Size      = new Size(640, 22),
            Font      = new Font("Segoe UI", 9f),
            ForeColor = Color.FromArgb(60, 65, 90),
            TextAlign = ContentAlignment.MiddleLeft
        };
        pnlBottom.Controls.Add(lblStatus);

        // ════════════════════════════════════════════════════
        // RIGHT PREVIEW PANEL
        // ════════════════════════════════════════════════════
        pnlPreview = new Panel
        {
            Dock      = DockStyle.Right,
            Width     = 210,
            BackColor = Color.White,
        };
        // Left border
        pnlPreview.Paint += (s, e) =>
        {
            e.Graphics.DrawLine(new Pen(Color.FromArgb(210, 215, 230), 1), 0, 0, 0, pnlPreview.Height);
        };
        this.Controls.Add(pnlPreview);

        lblPreviewCaption = new Label
        {
            Text      = "BARCODE PREVIEW",
            Font      = new Font("Segoe UI", 8f, FontStyle.Bold),
            ForeColor = Color.FromArgb(100, 110, 140),
            Dock      = DockStyle.Top,
            Height    = 30,
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(248, 249, 253)
        };
        // Bottom border on caption
        lblPreviewCaption.Paint += (s, e) =>
        {
            var lbl = (Label)s!;
            e.Graphics.DrawLine(new Pen(Color.FromArgb(220, 223, 235), 1), 0, lbl.Height - 1, lbl.Width, lbl.Height - 1);
        };
        pnlPreview.Controls.Add(lblPreviewCaption);

        picPreview = new PictureBox
        {
            Dock        = DockStyle.Top,
            Height      = 100,
            SizeMode    = PictureBoxSizeMode.Zoom,
            BackColor   = Color.White,
            Padding     = new Padding(8)
        };
        pnlPreview.Controls.Add(picPreview);

        lblPreviewBarcode = new Label
        {
            Text      = "Click a row to preview",
            Font      = new Font("Segoe UI", 8f),
            ForeColor = Color.FromArgb(140, 145, 165),
            Dock      = DockStyle.Top,
            Height    = 22,
            TextAlign = ContentAlignment.MiddleCenter
        };
        pnlPreview.Controls.Add(lblPreviewBarcode);

        // Separator line
        var sepLine = new Panel
        {
            Dock      = DockStyle.Top,
            Height    = 1,
            BackColor = Color.FromArgb(220, 223, 235)
        };
        pnlPreview.Controls.Add(sepLine);

        // Hint at bottom
        var lblHint = new Label
        {
            Text      = "💡 Drag & drop .xlsx\nfiles onto the window",
            Font      = new Font("Segoe UI", 8f),
            ForeColor = Color.FromArgb(160, 165, 185),
            Dock      = DockStyle.Bottom,
            Height    = 42,
            TextAlign = ContentAlignment.MiddleCenter
        };
        pnlPreview.Controls.Add(lblHint);

        // ════════════════════════════════════════════════════
        // DATA GRID
        // ════════════════════════════════════════════════════
        grid = new DataGridView
        {
            Dock                        = DockStyle.Fill,
            AllowUserToAddRows          = false,
            AllowUserToDeleteRows       = false,
            ReadOnly                    = true,
            SelectionMode               = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect                 = false,
            RowHeadersVisible           = false,
            BorderStyle                 = BorderStyle.None,
            BackgroundColor             = Color.White,
            GridColor                   = Color.FromArgb(225, 228, 238),
            Font                        = new Font("Segoe UI", 9.5f),
            ColumnHeadersHeight         = 34,
            RowTemplate                 = { Height = 30 },
            AutoSizeRowsMode            = DataGridViewAutoSizeRowsMode.None,
            ScrollBars                  = ScrollBars.Both,
            CellBorderStyle             = DataGridViewCellBorderStyle.SingleHorizontal,
        };

        // Header style
        grid.ColumnHeadersDefaultCellStyle.BackColor  = Color.FromArgb(40, 70, 140);
        grid.ColumnHeadersDefaultCellStyle.ForeColor  = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font       = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Padding    = new Padding(6, 0, 0, 0);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(40, 70, 140);
        grid.EnableHeadersVisualStyles = false;

        // Row styles
        grid.DefaultCellStyle.Padding              = new Padding(6, 0, 0, 0);
        grid.DefaultCellStyle.SelectionBackColor   = Color.FromArgb(210, 225, 255);
        grid.DefaultCellStyle.SelectionForeColor   = Color.FromArgb(20, 40, 100);
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(246, 248, 253);

        // ── Columns ──────────────────────────────────────────
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "#",
            Name       = "colRow",
            Width      = 48,
            DefaultCellStyle = {
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                ForeColor = Color.FromArgb(140, 145, 165)
            }
        });
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Name",
            Name       = "colName",
            Width      = 200,
            Visible    = false,  // hidden until 3-column Excel is loaded
            DefaultCellStyle = { Font = new Font("Segoe UI", 9.5f) }
        });
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText   = "Barcode",
            Name         = "colBarcode",
            Width = 350,
            MinimumWidth = 200,
            DefaultCellStyle = { Font = new Font("Consolas", 10f) }
        });
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = "Quantity",
            Name       = "colQty",
            Width      = 90,
            DefaultCellStyle = {
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                Font      = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            }
        });
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText   = "Status",
            Name         = "colStatus",
            MinimumWidth = 220,
            Width        = 260,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None
        });

        grid.SelectionChanged += grid_SelectionChanged;

        // ADD ORDER: Right panel first, then Fill (important for DockStyle)
        // Both already added above in correct order
        //this.Controls.Add(grid);
        pnlGridContainer = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(0, 200, 0, 0), // 👈 ده الـ padding اللي انت عايزه من فوق
            BackColor = Color.FromArgb(240, 242, 248)
        };

        this.Controls.Add(pnlGridContainer);
        pnlGridContainer.Controls.Add(grid);

        // grid يبقى داخل الكونتينر
        grid.Dock = DockStyle.Fill;
    }

    // ── Helper: toolbar icon button ──────────────────────────
    private static Button MakeToolbarButton(string text, int x, int y, int w, int h)
    {
        return new Button
        {
            Text      = text,
            Location  = new Point(x, y),
            Size      = new Size(w, h),
            BackColor = Color.FromArgb(40, 75, 165),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor    = Cursors.Hand,
            FlatAppearance = { BorderSize = 0 }
        };
    }

    // ── Helper: green action button ──────────────────────────
    private static Button MakeGreenButton(string text, int x, int y, int w, int h)
    {
        var b = new Button
        {
            Text      = text,
            Location  = new Point(x, y),
            Size      = new Size(w, h),
            BackColor = Color.FromArgb(16, 160, 100),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor    = Cursors.Hand,
            FlatAppearance = { BorderSize = 0 }
        };
        b.FlatAppearance.MouseOverBackColor = Color.FromArgb(12, 135, 82);
        return b;
    }

    // Keep old helper for any remaining references
    private static Button MakeButton(string text, int x, int y, int w, int h, Color backColor)
    {
        return new Button
        {
            Text      = text,
            Location  = new Point(x, y),
            Size      = new Size(w, h),
            BackColor = backColor,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font      = new Font("Segoe UI", 9f),
            Cursor    = Cursors.Hand,
            FlatAppearance = { BorderSize = 0 }
        };
    }
}
