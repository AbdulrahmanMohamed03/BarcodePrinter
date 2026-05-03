// ============================================================
// Forms/MainForm.cs — Primary application window
// ============================================================
using BarcodePrinter.Helpers;
using BarcodePrinter.Models;

namespace BarcodePrinter;

/// <summary>
/// The main application window.
/// Responsibilities:
///   1. Load and display Excel data in a DataGridView
///   2. Allow printer selection
///   3. Trigger batch print with progress feedback
///   4. Show barcode preview for selected row
/// </summary>
public partial class MainForm : Form
{
    // ── State ────────────────────────────────────────────────
    private List<BarcodeRow> _rows = new();
    private AppSettings _settings  = AppSettings.Load();
    private CancellationTokenSource? _printCts;

    // ── Constructor ──────────────────────────────────────────
    public MainForm()
    {
        InitializeComponent();
        ApplySettings();
        Logger.Info("Application started.");
    }

    // ────────────────────────────────────────────────────────
    // INITIALISATION
    // ────────────────────────────────────────────────────────

    private void ApplySettings()
    {
        // Populate printer combo
        RefreshPrinterList();

        // Restore last printer selection
        if (!string.IsNullOrEmpty(_settings.PrinterName))
        {
            int idx = cboPrinter.FindStringExact(_settings.PrinterName);
            if (idx >= 0) cboPrinter.SelectedIndex = idx;
        }
    }

    private void RefreshPrinterList()
    {
        cboPrinter.Items.Clear();
        string[] printers = RawPrinter.GetInstalledPrinters();
        foreach (string p in printers)
            cboPrinter.Items.Add(p);

        if (cboPrinter.Items.Count > 0)
            cboPrinter.SelectedIndex = 0;

        Logger.Info($"Found {printers.Length} installed printer(s).");
    }

    // ────────────────────────────────────────────────────────
    // BUTTON — Upload Excel
    // ────────────────────────────────────────────────────────

    private void btnUpload_Click(object sender, EventArgs e)
    {
        using var dlg = new OpenFileDialog
        {
            Title  = "Select Excel File",
            Filter = "Excel Files (*.xlsx)|*.xlsx|All Files (*.*)|*.*",
            FilterIndex = 1
        };

        // Restore last directory
        if (!string.IsNullOrEmpty(_settings.LastFilePath))
        {
            string? dir = Path.GetDirectoryName(_settings.LastFilePath);
            if (dir != null && Directory.Exists(dir))
                dlg.InitialDirectory = dir;
        }

        if (dlg.ShowDialog() != DialogResult.OK)
            return;

        LoadExcelFile(dlg.FileName);
    }

    private void LoadExcelFile(string path)
    {
        lblFile.Text = $"Loading: {Path.GetFileName(path)}...";
        Application.DoEvents();

        try
        {
            _rows = ExcelReader.Read(path);

            _settings.LastFilePath = path;
            _settings.Save();

            PopulateGrid();

            int valid    = _rows.Count(r => r.IsValid);
            int invalid  = _rows.Count(r => !r.IsValid);
            int totalQty = _rows.Sum(r => r.IsValid ? r.Quantity : 0);

            string labelInfo = BuildLabelCountString(totalQty);

            lblFile.Text   = $"File: {Path.GetFileName(path)}";
            lblStatus.Text = $"Loaded {_rows.Count} rows — {valid} valid ({labelInfo})" +
                             (invalid > 0 ? $", {invalid} invalid (red)" : "");

            btnPrint.Enabled = valid > 0;

            Logger.Info($"Loaded file: {path}. Valid: {valid}, Invalid: {invalid}");
        }
        catch (Exception ex)
        {
            lblFile.Text   = "No file loaded";
            lblStatus.Text = $"Error: {ex.Message}";
            MessageBox.Show(
                $"Failed to read the Excel file:\n\n{ex.Message}",
                "Excel Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            Logger.Error("LoadExcelFile failed", ex);
        }
    }

    private string BuildLabelCountString(int totalQty)
    {
        return _settings.Label.SizeMode switch
        {
            Models.LabelSizeMode.Split25x38 =>
                $"{totalQty} barcodes → {(int)Math.Ceiling(totalQty / 2.0)} physical labels (25×38 Split)",
            Models.LabelSizeMode.Single25x50 =>
                $"{totalQty} labels (25×50 single)",
            _ => _settings.Label.DoubleRow
                ? $"{totalQty} barcodes → {(int)Math.Ceiling(totalQty / 2.0)} labels (double-column)"
                : $"{totalQty} labels"
        };
    }

    // ────────────────────────────────────────────────────────
    // GRID POPULATION
    // ────────────────────────────────────────────────────────

    private void PopulateGrid()
    {
        grid.Rows.Clear();

        bool showName = _rows.Any(r => !string.IsNullOrWhiteSpace(r.Name));
        // Show/hide Name column based on whether data has names
        grid.Columns["colName"].Visible = showName;

        foreach (var row in _rows)
        {
            int idx = grid.Rows.Add(
                row.RowNumber,
                row.Name,
                row.Barcode,
                row.IsValid ? row.Quantity.ToString() : "",
                row.IsValid ? "✓ Valid" : $"✗ {row.ValidationError}"
            );

            // Highlight invalid rows in light red
            if (!row.IsValid)
            {
                grid.Rows[idx].DefaultCellStyle.BackColor = Color.FromArgb(255, 220, 220);
                grid.Rows[idx].DefaultCellStyle.ForeColor = Color.DarkRed;
            }
        }

        // Auto-size columns for readability
        grid.AutoResizeColumns(DataGridViewAutoSizeColumnsMode.AllCells);
    }

    // ────────────────────────────────────────────────────────
    // GRID SELECTION — show barcode preview
    // ────────────────────────────────────────────────────────

    private void grid_SelectionChanged(object sender, EventArgs e)
    {
        if (grid.SelectedRows.Count == 0) return;

        int rowIdx = grid.SelectedRows[0].Index;
        if (rowIdx < 0 || rowIdx >= _rows.Count) return;

        var row = _rows[rowIdx];
        if (!row.IsValid || string.IsNullOrWhiteSpace(row.Barcode)) return;

        // Render preview asynchronously to keep UI responsive
        Task.Run(() =>
        {
            var bmp = BarcodePreview.Render(row.Barcode,
                picPreview.Width > 0 ? picPreview.Width : 300,
                picPreview.Height > 0 ? picPreview.Height : 100);

            this.Invoke(() =>
            {
                picPreview.Image?.Dispose();
                picPreview.Image = bmp;
                lblPreviewBarcode.Text = $"Preview: {row.Barcode}";
            });
        });
    }

    // ────────────────────────────────────────────────────────
    // BUTTON — Print
    // ────────────────────────────────────────────────────────

    private async void btnPrint_Click(object sender, EventArgs e)
    {
        // ── Validate printer selection ───────────────────────
        if (cboPrinter.SelectedItem == null)
        {
            MessageBox.Show(
                "Please select a printer from the dropdown list.\n\n" +
                "If no printers appear, install the TSC TDP-225 driver first.",
                "No Printer Selected",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        string printerName = cboPrinter.SelectedItem.ToString()!;

        // ── Confirm ──────────────────────────────────────────
        var validRows = _rows.Where(r => r.IsValid).ToList();
        int totalQty  = validRows.Sum(r => r.Quantity);
        var sizeMode  = _settings.Label.SizeMode;
        bool dbl      = _settings.Label.DoubleRow && sizeMode == Models.LabelSizeMode.Classic;
        int bigLabels = (sizeMode == Models.LabelSizeMode.Split25x38 || dbl)
            ? (int)Math.Ceiling(totalQty / 2.0)
            : totalQty;

        string modeStr = sizeMode switch
        {
            Models.LabelSizeMode.Split25x38  => "25×38 Split (2 labels side-by-side)",
            Models.LabelSizeMode.Single25x50 => "2.5×5 cm Single Label",
            _ => dbl ? "Classic Double Column (2 per label)" : "Classic Single Column"
        };

        var confirm = MessageBox.Show(
            $"Ready to print:\n\n" +
            $"  Printer : {printerName}\n" +
            $"  Mode    : {modeStr}\n" +
            $"  Barcodes: {validRows.Count} rows, {totalQty} total\n" +
            $"  Labels  : {bigLabels} physical labels\n\n" +
            "Continue?",
            "Confirm Print",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (confirm != DialogResult.Yes) return;

        // ── Save printer to settings ─────────────────────────
        _settings.PrinterName = printerName;
        _settings.Save();

        // ── Start print job ──────────────────────────────────
        SetPrintingState(true);
        _printCts = new CancellationTokenSource();

        try
        {
            await PrintBatchAsync(printerName, validRows, _printCts.Token);

            lblStatus.Text = $"✓ Print complete — {totalQty} barcodes → {bigLabels} labels sent to '{printerName}'";
            Logger.Info($"Print job complete. {totalQty} qty, {bigLabels} labels, {validRows.Count} rows.");
            MessageBox.Show(
                $"Print job sent successfully!\n\n{totalQty} barcodes → {bigLabels} physical labels dispatched.",
                "Print Complete",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
        catch (OperationCanceledException)
        {
            lblStatus.Text = "Print cancelled by user.";
            Logger.Info("Print cancelled.");
        }
        catch (Exception ex)
        {
            lblStatus.Text = $"Print error: {ex.Message}";
            Logger.Error("Print failed", ex);
            MessageBox.Show(
                $"Printing failed:\n\n{ex.Message}\n\n" +
                "Check that:\n" +
                "• The printer is powered on and connected\n" +
                "• Labels are loaded correctly\n" +
                "• The correct printer is selected\n" +
                "• You have permission to print to this printer",
                "Print Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
        finally
        {
            SetPrintingState(false);
            _printCts?.Dispose();
            _printCts = null;
        }
    }

    // ────────────────────────────────────────────────────────
    // PRINT ENGINE
    // ────────────────────────────────────────────────────────

    private async Task PrintBatchAsync(
        string printerName,
        List<BarcodeRow> rows,
        CancellationToken ct)
    {
        progressBar.Minimum = 0;
        progressBar.Maximum = rows.Count;
        progressBar.Value   = 0;

        // Run the print loop on a background thread so the UI stays responsive
        await Task.Run(() =>
        {
            ct.ThrowIfCancellationRequested();

            var sizeMode = _settings.Label.SizeMode;

            if (sizeMode == Models.LabelSizeMode.Split25x38
                || sizeMode == Models.LabelSizeMode.Single25x50
                || _settings.Label.DoubleRow)
            {
                // وضع الخانتين أو المقاسات الجديدة:
                // نبني TSPL كامل دفعة واحدة ونبعته
                this.Invoke(() => lblStatus.Text = "Building print job...");
                string tspl = TsplBuilder.BuildBatch(rows, _settings.Label);
                Logger.Info($"Sending batch ({sizeMode}) to printer...");
                RawPrinter.SendRaw(printerName, tspl);
                this.Invoke(() =>
                {
                    progressBar.Value = rows.Count;
                    lblStatus.Text = $"Sent {rows.Count} rows to printer.";
                });
            }
            else
            {
                // وضع الخانة الواحدة (Classic Single): نبعت كل صف لوحده مع progress
                foreach (var row in rows)
                {
                    ct.ThrowIfCancellationRequested();
                    string tspl = TsplBuilder.BuildLabel(row, _settings.Label);
                    Logger.Info($"Sending row {row.RowNumber}: barcode={row.Barcode}, qty={row.Quantity}");
                    RawPrinter.SendRaw(printerName, tspl);
                    this.Invoke(() =>
                    {
                        progressBar.Value++;
                        lblStatus.Text =
                            $"Printing {progressBar.Value}/{rows.Count}: {row.Barcode} × {row.Quantity}";
                    });
                }
            }
        }, ct);
    }

    // ────────────────────────────────────────────────────────
    // BUTTON — Cancel Print
    // ────────────────────────────────────────────────────────

    private void btnCancel_Click(object sender, EventArgs e)
    {
        _printCts?.Cancel();
    }

    // ────────────────────────────────────────────────────────
    // BUTTON — Label Settings
    // ────────────────────────────────────────────────────────

    private void btnSettings_Click(object sender, EventArgs e)
    {
        using var dlg = new LabelSettingsForm(_settings.Label);
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            _settings.Label = dlg.Result;
            _settings.Save();
            Logger.Info("Label settings updated and saved.");
        }
    }

    // ────────────────────────────────────────────────────────
    // BUTTON — Refresh printers
    // ────────────────────────────────────────────────────────

    private void btnRefreshPrinters_Click(object sender, EventArgs e)
    {
        string? current = cboPrinter.SelectedItem?.ToString();
        RefreshPrinterList();

        // Try to restore previous selection
        if (current != null)
        {
            int idx = cboPrinter.FindStringExact(current);
            if (idx >= 0) cboPrinter.SelectedIndex = idx;
        }
    }

    // ────────────────────────────────────────────────────────
    // UI STATE HELPERS
    // ────────────────────────────────────────────────────────

    private void SetPrintingState(bool printing)
    {
        btnPrint.Enabled  = !printing && _rows.Any(r => r.IsValid);
        btnUpload.Enabled = !printing;
        btnCancel.Enabled = printing;
        btnSettings.Enabled = !printing;
        progressBar.Visible = printing;

        if (!printing)
        {
            progressBar.Value = 0;
        }
    }

    // ────────────────────────────────────────────────────────
    // DRAG-AND-DROP — drop Excel file onto window
    // ────────────────────────────────────────────────────────

    protected override void OnDragEnter(DragEventArgs e)
    {
        if (e.Data?.GetDataPresent(DataFormats.FileDrop) == true)
            e.Effect = DragDropEffects.Copy;
        base.OnDragEnter(e);
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
        {
            string file = files[0];
            if (file.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase))
                LoadExcelFile(file);
            else
                MessageBox.Show("Please drop an .xlsx file.", "Invalid File",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        base.OnDragDrop(e);
    }

    // ────────────────────────────────────────────────────────
    // FORM CLOSING
    // ────────────────────────────────────────────────────────

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_printCts != null && !_printCts.IsCancellationRequested)
        {
            var result = MessageBox.Show(
                "A print job is in progress. Cancel it and exit?",
                "Exit Confirmation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (result != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            _printCts.Cancel();
        }

        _settings.Save();
        Logger.Info("Application closing.");
        base.OnFormClosing(e);
    }
}
